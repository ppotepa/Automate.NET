#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
project="$repo_root/src/Hosts/Automate.NET.Cli/Automate.NET.Cli.csproj"
tool="Automate.NET.Cli"
package_directory="$(mktemp -d "${TMPDIR:-/tmp}/automate-net.XXXXXX")"
trap 'rm -rf "$package_directory"' EXIT

command -v dotnet >/dev/null 2>&1 || {
  echo "The .NET SDK is required. Install .NET 8 SDK and run this installer again." >&2
  exit 1
}

dotnet pack "$project" --configuration Release --artifacts-path "$package_directory/build" --output "$package_directory" --nologo
package="$(find "$package_directory" -maxdepth 1 -type f -name "$tool.*.nupkg" -print -quit)"
if [[ -z "$package" ]]; then
  echo "The CLI package was not produced." >&2
  exit 1
fi

package_name="$(basename "$package")"
version="${package_name#"$tool."}"
version="${version%.nupkg}"

action=install
if dotnet tool list --global 2>/dev/null | awk -v id="$tool" 'tolower($1) == tolower(id) { found=1 } END { exit !found }'; then
  action=update
fi
config="$package_directory/NuGet.Config"
echo '<configuration><packageSources><clear /><add key="checkout" value="." /></packageSources></configuration>' > "$config"
dotnet tool "$action" --global "$tool" --version "$version" --configfile "$config"

echo "Installed Automate.NET $version as the 'automate' command."
automate --help
