[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$repoRoot = $PSScriptRoot
$project = Join-Path $repoRoot "src\Hosts\Automate.NET.Cli\Automate.NET.Cli.csproj"
$tool = "Automate.NET.Cli"
$tempPackageDirectory = Join-Path ([IO.Path]::GetTempPath()) ("automate-net-" + [Guid]::NewGuid().ToString("N"))

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "The .NET SDK is required. Install .NET 8 SDK and run this installer again."
}

if (-not (Test-Path -LiteralPath $project)) {
    throw "Could not find the Automate.NET CLI project: $project"
}

New-Item -ItemType Directory -Path $tempPackageDirectory -Force | Out-Null
try {
    Push-Location $repoRoot
    & dotnet pack $project --configuration Release --artifacts-path (Join-Path $tempPackageDirectory "build") --output $tempPackageDirectory --nologo
    if ($LASTEXITCODE -ne 0) { throw "dotnet pack failed with exit code $LASTEXITCODE." }

    $package = Get-ChildItem -LiteralPath $tempPackageDirectory -Filter "$tool.*.nupkg" | Select-Object -First 1
    if ($null -eq $package) { throw "The CLI package was not produced." }
    $version = $package.BaseName.Substring($tool.Length + 1)
    $installed = @(& dotnet tool list --global 2>$null) | Where-Object { $_ -match "^$([Regex]::Escape($tool))\s" }
    $action = if ($installed) { "update" } else { "install" }
    $config = Join-Path $tempPackageDirectory "NuGet.Config"
    '<configuration><packageSources><clear /><add key="checkout" value="." /></packageSources></configuration>' |
        Set-Content -LiteralPath $config -Encoding utf8
    & dotnet tool $action --global $tool --version $version --configfile $config
    if ($LASTEXITCODE -ne 0) { throw "The global tool installation failed with exit code $LASTEXITCODE." }

    Write-Host "Installed Automate.NET $version as the 'automate' command."
    & automate --help
    if ($LASTEXITCODE -ne 0) { throw "automate --help failed with exit code $LASTEXITCODE." }
}
finally {
    Pop-Location
    if (Test-Path -LiteralPath $tempPackageDirectory) {
        Remove-Item -LiteralPath $tempPackageDirectory -Recurse -Force
    }
}
