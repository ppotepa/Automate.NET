#requires -Version 7.0
# Run after dotnet pack. Measure build time only, excluding restore and execution.
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Feed,
    [Parameter(Mandatory)] [string] $ArtifactsPath,
    [string[]] $Sizes = @(1, 10, 30),
    [ValidateRange(1, 100)] [int] $Repetitions = 3
)
$ErrorActionPreference = 'Stop'
$counts = @($Sizes -split ',' | ForEach-Object { [int] $_ } | Sort-Object -Unique)
if (!$counts.Count -or $counts[0] -lt 1) { throw 'Sizes must be positive integers.' }
$feedPath = (Resolve-Path -LiteralPath $Feed).Path
$packages = @(Get-ChildItem -LiteralPath $feedPath -Filter 'Automate.NET.Build.*.nupkg' -File)
if ($packages.Count -ne 1) { throw 'Use a feed containing exactly one Automate.NET.Build version.' }
$version = $packages[0].Name.Substring('Automate.NET.Build.'.Length).Replace('.nupkg', '')
$run = Join-Path ([IO.Path]::GetFullPath($ArtifactsPath)) ("autocs build " + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($run)
$config = Join-Path $run 'NuGet.Config'
@"
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$([System.Security.SecurityElement]::Escape($feedPath))" />
    <add key="nuget" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="Automate.NET.*" /></packageSource>
    <packageSource key="nuget"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@ | Set-Content -LiteralPath $config

function Measure-Consumer([int] $Size, [int] $Round) {
    $trial = Join-Path $run "run-$Round-size-$Size"
    $project = Join-Path $trial 'consumer'
    $output = Join-Path $trial 'build'
    $terms = foreach ($i in 1..$Size) {
        # Identical leaf names must remain distinct in the intermediate directory.
        $folder = Join-Path $project "Feature$i"
        [void][IO.Directory]::CreateDirectory($folder)
        $file = Join-Path $folder 'Probe.autocs'
        @"
static class Feature$i
{
    public const int Revision = 0;
    public static async Task<string> ProbeAsync()
    {
        version := `$dotnet --version;
        return version;
    }
}
"@ | Set-Content -LiteralPath $file
        "Feature$i.Revision"
    }
    "Console.WriteLine($($terms -join ' + '));" | Set-Content -LiteralPath (Join-Path $project 'Program.cs')
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Automate.NET.Build" Version="$version" />
  </ItemGroup>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $project 'Consumer.csproj')

    $buildArgs = @($project, '--artifacts-path', $output, '-m:1')
    dotnet restore @buildArgs --configfile $config --packages (Join-Path $run 'packages') *> (Join-Path $trial 'restore.log')
    if ($LASTEXITCODE) { throw "Restore failed. See $trial/restore.log" }
    foreach ($stage in 'cold', 'noop', 'edit') {
        if ($stage -eq 'edit') {
            # Change one byte of the final source and preserve its timestamp.
            $stamp = [IO.File]::GetLastWriteTimeUtc($file)
            [IO.File]::WriteAllText($file, [IO.File]::ReadAllText($file).Replace('Revision = 0', 'Revision = 1'))
            [IO.File]::SetLastWriteTimeUtc($file, $stamp)
        }
        $log = Join-Path $trial "$stage.log"
        $timer = [Diagnostics.Stopwatch]::StartNew()
        dotnet build @buildArgs --no-restore -c Release -v:normal --tl:off *> $log
        $timer.Stop()
        if ($LASTEXITCODE) { throw "Build failed. See $log" }

        $commands = @(Select-String -LiteralPath $log -Pattern '^\s*dotnet\s+.*AUTOMATE_COMPILER')
        $batches = @($commands | Where-Object { $_.Line -match '\s--batch\s' }).Count
        $csc = @(Select-String -LiteralPath $log -Pattern '\bcsc(\.dll|\.exe)?\b.*/out:').Count
        if ($stage -eq 'cold') { $batched = $batches -gt 0 }
        $expected = if ($batched) { 1 } else { $Size }
        if ($commands.Count -ne $expected -or $batches -ne [int]$batched -or $csc -ne [int]($stage -ne 'noop')) {
            throw "Unexpected translator or C# compiler count. See $log"
        }
        $result = dotnet (Join-Path $output 'bin/Consumer/release/Consumer.dll')
        if ($LASTEXITCODE -or $result -ne [string][int]($stage -eq 'edit')) { throw "Wrong assembly result '$result' after $stage in $trial." }
        [pscustomobject]@{
            Round = $Round; Size = $Size; Stage = $stage; Ms = $timer.ElapsedMilliseconds
            Translations = $commands.Count; Batches = $batches; Csc = $csc
        }
    }
}

Write-Host "Measuring Automate.NET.Build $version with SDK $(dotnet --version) in $run"
$null = Measure-Consumer 1 0 # Warm up the toolchain before timing fresh consumers.
$rows = foreach ($round in 1..$Repetitions) {
    for ($i = 0; $i -lt $counts.Count; $i++) {
        Measure-Consumer $counts[($i + $round - 1) % $counts.Count] $round
    }
}
$rows | Export-Csv -NoTypeInformation -LiteralPath (Join-Path $run 'timings.csv')
$summary = foreach ($series in $rows | Group-Object Size, Stage) {
    $times = @($series.Group.Ms | Sort-Object)
    $middle = [int][Math]::Floor($times.Count / 2)
    $item = $series.Group[0]
    [pscustomobject]@{
        Size = $item.Size; Stage = $item.Stage; Samples = $times.Count
        MedianMs = ($times[$middle] + $times[-1 - $middle]) / 2
        MinMs = $times[0]; MaxMs = $times[-1]; Translations = $item.Translations; Csc = $item.Csc
    }
}
$summary | Export-Csv -NoTypeInformation -LiteralPath (Join-Path $run 'summary.csv')
$summary | Format-Table
