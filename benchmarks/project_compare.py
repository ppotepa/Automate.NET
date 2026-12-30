"""Compare the nine original process tasks as one program per implementation."""

import argparse
import json
import os
import subprocess
import tempfile
import textwrap
import xml.etree.ElementTree as ET
from pathlib import Path
from xml.sax.saxutils import quoteattr

import tiktoken

from run import ENCODINGS, HERE, REPO, VARIANTS, read


def program(variant, cases):
    imports = "using System.Xml.Linq;"
    if variant == "library":
        imports += "\nusing static Automate.NET.Hosting.AutomateProcess;"
    blocks = [imports]
    for case in cases:
        path = case if variant == "compact" else case.with_suffix(".cs")
        body = read(path).removeprefix("using System.Xml.Linq;").lstrip()
        blocks.append("{\n" + textwrap.indent(body, "    ") + "\n}")
    if variant != "compact":
        # These fixtures use simple arguments separated by a single space.
        call = 'Capture("{tool}", args)' if variant == "standalone" else 'CaptureAsync("{tool}", args.Split(\' \'))'
        blocks.append("\n".join(
            f"static Task<string> {name}(string args) => {call.format(tool=name.lower())};"
            for name in ("Git", "Dotnet")
        ))
    if variant == "standalone":
        blocks.append(read(HERE / "capture.cs"))
    return "\n\n".join(blocks) + "\n"


def project(variant, version):
    package = {"library": "Automate.NET.Hosting", "compact": "Automate.NET.Build"}.get(variant)
    reference = f"""  <ItemGroup>
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
""" if package else ""
    return f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
{reference}</Project>
"""


def build(work, variant, version, cases):
    folder = work / variant
    folder.mkdir()
    source = folder / ("Program.autocs" if variant == "compact" else "Program.cs")
    csproj = folder / "Report.csproj"
    source.write_text(program(variant, cases), encoding="utf-8", newline="\n")
    csproj.write_text(project(variant, version), encoding="utf-8", newline="\n")
    output = work / "artifacts" / variant
    with (folder / "build.log").open("wb") as log:
        command = ["dotnet", "build", csproj, "-c", "Release", "--artifacts-path", output,
                   f"-p:RestoreConfigFile={work / 'NuGet.Config'}"]
        result = subprocess.run(command, cwd=folder, stdout=log, stderr=subprocess.STDOUT, timeout=240)
        if result.returncode:
            raise SystemExit(f"{variant} build failed. See {log.name}")
    return source, csproj, output / "bin/Report/release/Report.dll"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--feed", type=Path, required=True)
    parser.add_argument("--artifacts-path", type=Path, required=True)
    args = parser.parse_args()
    output = (args.artifacts_path / "project-compare").resolve()
    if output.is_relative_to(REPO):
        parser.error("Choose an artifacts directory outside the checkout.")
    feed = args.feed.resolve()
    props = ET.parse(REPO / "Directory.Build.props")
    version = "-".join(filter(None, (props.findtext(f"PropertyGroup/Version{k}") for k in ("Prefix", "Suffix"))))
    for package in ("Automate.NET.Build", "Automate.NET.Hosting"):
        if not (feed / f"{package}.{version}.nupkg").is_file():
            parser.error(f"Missing {package} {version} in {feed}")
    cases = sorted((HERE / "cases").glob("*.autocs"))
    if len(cases) != 9:
        parser.error("Expected the nine original process tasks.")

    output.mkdir(parents=True, exist_ok=True)
    report = output / "report.json"
    report.unlink(missing_ok=True)
    work = Path(tempfile.mkdtemp(prefix="run-", dir=output))
    os.environ.update(NUGET_PACKAGES=str(work / "packages"), DOTNET_NOLOGO="1", GIT_OPTIONAL_LOCKS="0")
    os.environ.setdefault("TIKTOKEN_CACHE_DIR", str(output / "tiktoken"))
    (work / "NuGet.Config").write_text(f"""<configuration>
  <packageSources>
    <clear />
    <add key="local" value={quoteattr(str(feed))} />
    <add key="nuget" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="Automate.NET.*" /></packageSource>
    <packageSource key="nuget"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
""", encoding="utf-8")

    projects = {name: build(work, name, version, cases) for name in VARIANTS}
    expected = None
    for name, (_, _, dll) in projects.items():
        process = subprocess.run(["dotnet", dll], cwd=REPO, capture_output=True, timeout=90, check=True)
        actual = process.stdout, process.stderr
        if expected is not None and actual != expected:
            raise SystemExit(f"Program output differs from standalone for {name}.")
        expected = actual

    results = {}
    print(f"{'Encoding':14} {'Variant':12} {'Source':>7} {'Project':>8} {'Total':>7}")
    for encoding in ENCODINGS:
        tokenizer = tiktoken.get_encoding(encoding)
        rows = results[encoding] = {}
        for name, (source, csproj, _) in projects.items():
            code, xml = (len(tokenizer.encode_ordinary(path.read_text(encoding="utf-8"))) for path in (source, csproj))
            rows[name] = {"source": code, "project": xml, "total": code + xml}
            print(f"{encoding:14} {name:12} {code:7} {xml:8} {code + xml:7}")
    data = {"workspace": work.name, "version": version, "cases": [p.stem for p in cases], "tokens": results}
    report.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
    print(f"Verified {len(cases)} tasks in {len(projects)} projects. Report: {report}")


if __name__ == "__main__":
    main()
