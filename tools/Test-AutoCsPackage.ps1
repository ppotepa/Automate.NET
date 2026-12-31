# Run after dotnet pack. Isolate NuGet so an older package with the same version cannot mask a packaging error.
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Feed,
    [Parameter(Mandatory)] [string] $ArtifactsPath
)
$ErrorActionPreference = 'Stop'
$feedPath = (Resolve-Path -LiteralPath $Feed).Path
$version = ([xml](Get-Content -Raw (Join-Path $PSScriptRoot '../Directory.Build.props'))).Project.PropertyGroup
$packageVersion = $version.VersionPrefix
if ($version.VersionSuffix) { $packageVersion += '-' + $version.VersionSuffix }
if (!(Test-Path -LiteralPath (Join-Path $feedPath "Automate.NET.Build.$packageVersion.nupkg"))) {
    throw "Pack the solution into $feedPath before testing."
}
$workspace = Join-Path ([IO.Path]::GetFullPath($ArtifactsPath)) ("package test " + [guid]::NewGuid().ToString('N'))
$project = Join-Path $workspace 'consumer'
$output = Join-Path $workspace 'build'
[void][IO.Directory]::CreateDirectory((Join-Path $project 'nested folder'))
$consumerArgs = @($project, '--artifacts-path', $output, '--no-restore', '-c', 'Release', '-v:q')

function Assert-ConsumerBuild([string] $Expected, [string[]] $Properties = @()) {
    dotnet build @consumerArgs @Properties
    if ($LASTEXITCODE) { throw "Consumer build failed for '$Expected'." }
    $result = dotnet (Join-Path $output 'bin/Smoke/release/Smoke.dll')
    if ($LASTEXITCODE -or $result -cne $Expected) { throw "Expected '$Expected', got '$result'." }
}

$previousCache = $env:NUGET_PACKAGES
try {
    $env:NUGET_PACKAGES = Join-Path $workspace 'packages'
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <DefineConstants>DEMO;SECOND;`$(SmokeSymbol)</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Automate.NET.Build" Version="$packageVersion" />
  </ItemGroup>
  <Target Name="SimulateCoarseTimestamps" BeforeTargets="CopyFilesToOutputDirectory"
          Condition="'`$(SmokeCollision)' == 'true'">
    <Touch Files="@(IntermediateAssembly);`$(TargetPath)" Time="2020-01-02T00:00:00Z" />
    <Error Condition="'`$(SmokeInterrupt)' == 'true'" Text="Test interruption before copy" />
  </Target>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $project 'Smoke.csproj')
    @'
using static Automate.NET.Hosting.AutomateProcess;

var result = await RunAsync("dotnet", "--version");
var version = await Probe.GetVersion();
if (!result.IsOk || !version.EndsWith(result.StdOut.Trim()) || result.StdOut.Length == 0)
    throw new Exception("Process results disagree.");
Console.WriteLine($"{Extra.Tag} {version}");
'@ | Set-Content -LiteralPath (Join-Path $project 'Regular.cs')
    $first = Join-Path $project 'Program.autocs'
    @'
#if DEMO && SECOND && NET8_0_OR_GREATER
static class Probe
{
    public static async Task<string> GetVersion()
    {
#if ALTERNATE
        other := $dotnet --version;
        return "alt " + other;
#else
        version := $dotnet --version;
        return version;
#endif
    }
}
#else
#error Missing project symbols
#endif
'@ | Set-Content -LiteralPath $first
    $second = Join-Path $project 'nested folder/Program.autocs'
    $extraSource = @'
#if EXTRA
static class Extra { public const string Tag = "v3"; }
#else
static class Extra { public const string Tag = "v1"; }
#endif
'@
    $extraSource | Set-Content -LiteralPath $second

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
"@ | Set-Content -LiteralPath (Join-Path $workspace 'NuGet.Config')
    dotnet restore $project --artifacts-path $output --configfile (Join-Path $workspace 'NuGet.Config')
    if ($LASTEXITCODE) { throw 'Consumer restore failed.' }
    $sdk = dotnet --version
    Assert-ConsumerBuild "v1 $sdk"

    # Nested sources with matching leaf names must keep distinct outputs. Backdate
    # both so a no-op rewrite would be visible even on coarse timestamp filesystems.
    $generated = Join-Path $output 'obj/Smoke/release/autocs'
    $outer = Join-Path $generated 'Program.autocs.g.cs'
    $inner = Join-Path $generated 'nested folder/Program.autocs.g.cs'
    $stamp = [DateTime]::new(2020, 1, 2, 0, 0, 0, [DateTimeKind]::Utc)
    foreach ($path in $outer, $inner) { [IO.File]::SetLastWriteTimeUtc($path, $stamp) }
    Assert-ConsumerBuild "v1 $sdk"
    foreach ($path in $outer, $inner) {
        if ([IO.File]::GetLastWriteTimeUtc($path) -ne $stamp) { throw "Unchanged build rewrote $path." }
    }

    # Content must invalidate the cache even when size and timestamp match.
    $sourceTime = [IO.File]::GetLastWriteTimeUtc($second)
    $extraSource.Replace('v1', 'v2') | Set-Content -LiteralPath $second
    [IO.File]::SetLastWriteTimeUtc($second, $sourceTime)
    Assert-ConsumerBuild "v2 $sdk" '-p:SmokeCollision=true'
    $intermediate = Join-Path $output 'obj/Smoke/release/Smoke.dll'
    $assembly = Join-Path $output 'bin/Smoke/release/Smoke.dll'
    if ((Get-FileHash -LiteralPath $intermediate).Hash -ne (Get-FileHash -LiteralPath $assembly).Hash) {
        throw 'The assembly in bin differs from the compiler output.'
    }

    # Leave obj at v1 and bin at v2. Both retrying and reverting must produce the chosen version.
    foreach ($retry in 'v1', 'v2') {
        $extraSource | Set-Content -LiteralPath $second
        $log = dotnet build @consumerArgs -p:SmokeCollision=true -p:SmokeInterrupt=true 2>&1 | Out-String
        if (!$LASTEXITCODE -or $log -notmatch 'Test interruption before copy') {
            throw "Expected a simulated interruption before copying. $log"
        }
        $extraSource.Replace('v1', $retry) | Set-Content -LiteralPath $second
        Assert-ConsumerBuild "$retry $sdk" '-p:SmokeCollision=true'
        $extraSource.Replace('v1', 'v2') | Set-Content -LiteralPath $second
        Assert-ConsumerBuild "v2 $sdk"
    }

    # Check deletion and corruption independently. Reusing the previous assembly
    # would also print v2, so verify recovery of the generated files themselves.
    $original = [IO.File]::ReadAllText($outer)
    Rename-Item -LiteralPath $outer -NewName 'Program.saved'
    Assert-ConsumerBuild "v2 $sdk"
    if ([IO.File]::ReadAllText($outer) -cne $original) { throw 'Missing generated file was not restored.' }
    $original = [IO.File]::ReadAllText($inner)
    $outputTime = [IO.File]::GetLastWriteTimeUtc($inner)
    [IO.File]::WriteAllText($inner, $original.Replace('"v2"', '"xx"'))
    [IO.File]::SetLastWriteTimeUtc($inner, $outputTime)
    Assert-ConsumerBuild "v2 $sdk"
    if ([IO.File]::ReadAllText($inner) -cne $original) { throw 'Stale generated file was not repaired.' }

    # Neither source changed. Switching the active binding still requires translation.
    Assert-ConsumerBuild "v2 alt $sdk" '-p:SmokeSymbol=ALTERNATE'
    # This symbol changes ordinary C# while leaving the generated text unchanged.
    Assert-ConsumerBuild "v3 $sdk" '-p:SmokeSymbol=EXTRA'
    Assert-ConsumerBuild "v2 $sdk" '-p:SmokeSymbol=extra'
    Assert-ConsumerBuild "v2 $sdk"
    foreach ($mode in 'annotations', 'warnings', 'enable') {
        Assert-ConsumerBuild "v2 $sdk" "-p:Nullable=$mode"
        foreach ($path in $outer, $inner) {
            $directive = Get-Content -LiteralPath $path -First 1
            $expected = if ($mode -eq 'enable') { '#nullable enable' } else { "#nullable enable $mode" }
            if ($directive -cne $expected) { throw "Expected $expected in $path, got $directive." }
        }
    }

    foreach ($case in @(
        @{ Source = 'oops := $;'; Diagnostic = 'AUTOCS001' },
        @{ Source = 'static class Extra { public const string Tag = Unknown; }'; Diagnostic = 'CS0103' }
    )) {
        Set-Content -LiteralPath $second -Value ("// first line" + [Environment]::NewLine + $case.Source)
        $log = dotnet build @consumerArgs 2>&1 | Out-String
        if (!$LASTEXITCODE -or $log -notmatch "nested folder[/\\]Program\.autocs\(2,\d+\).*error $($case.Diagnostic)") {
            throw "Expected $($case.Diagnostic) in the second source line. $log"
        }
    }

    # Keep the C# entry point unchanged. Removing one source, then the last source,
    # must invalidate the previous assembly without a clean or a project edit.
    $extraSource | Set-Content -LiteralPath $second
    foreach ($source in $second, $first) {
        Assert-ConsumerBuild "v1 $sdk"
        Rename-Item -LiteralPath $source -NewName 'Program.disabled'
        $log = dotnet build @consumerArgs 2>&1 | Out-String
        $symbol = if ($source -eq $second) { 'Extra' } else { 'Probe' }
        if (!$LASTEXITCODE -or $log -notmatch "Regular\.cs\(\d+,\d+\).*error CS0103.*\b$symbol\b") {
            throw "Expected a missing symbol after removing $source. $log"
        }
        if ($source -eq $second) {
            $extraSource | Set-Content -LiteralPath (Join-Path $project 'Extra.cs')
        }
    }
    Write-Output "Package $packageVersion passed mixed-source, incremental, symbol, diagnostic and removal tests in $workspace"
}
finally {
    $env:NUGET_PACKAGES = $previousCache
}
