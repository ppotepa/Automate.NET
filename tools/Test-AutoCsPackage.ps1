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
    <DefineConstants>DEMO;SECOND</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Automate.NET.Build" Version="$packageVersion" />
  </ItemGroup>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $project 'Smoke.csproj')
    'static class Regular { public const string Label = "ok"; }' | Set-Content -LiteralPath (Join-Path $project 'Regular.cs')
    @'
#if DEMO && SECOND
version := $dotnet --version;
Console.WriteLine($"{Regular.Label} {Extra.Size(version)}");
#else
#error Missing project symbols
#endif
'@ | Set-Content -LiteralPath (Join-Path $project 'Program.autocs')
    $second = Join-Path $project 'nested folder/Program.autocs'
    'static class Extra { public static int Size(string arg) => arg.Length; }' | Set-Content -LiteralPath $second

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
    dotnet build $project --artifacts-path $output --no-restore -c Release
    if ($LASTEXITCODE) { throw 'Consumer build failed.' }
    $result = dotnet (Join-Path $output 'bin/Smoke/release/Smoke.dll')
    if ($LASTEXITCODE -or $result -notmatch '^ok [1-9][0-9]*$') { throw "Unexpected output: $result" }

    foreach ($case in @(
        @{ Source = 'oops := $;'; Diagnostic = 'AUTOCS001' },
        @{ Source = 'static class Extra { public static int Size(string s) => Unknown; }'; Diagnostic = 'CS0103' }
    )) {
        Set-Content -LiteralPath $second -Value ("// first line" + [Environment]::NewLine + $case.Source)
        $log = dotnet build $project --artifacts-path $output --no-restore -c Release 2>&1 | Out-String
        if (!$LASTEXITCODE -or $log -notmatch "nested folder[/\\]Program\.autocs\(2,\d+\).*error $($case.Diagnostic)") {
            throw "Expected $($case.Diagnostic) in the second source line. $log"
        }
    }
    Write-Output "Package $packageVersion passed mixed-source, symbol and diagnostic tests in $workspace"
}
finally {
    $env:NUGET_PACKAGES = $previousCache
}
