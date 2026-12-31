"""Compare the nine original process tasks as one program per implementation."""

import argparse
import itertools
import json
import os
import re
import statistics
import subprocess
import tempfile
import textwrap
import xml.etree.ElementTree as ET
from functools import cache
from pathlib import Path
from xml.sax.saxutils import quoteattr

import tiktoken

from run import ENCODINGS, HERE, REPO, read

TOOLS = ("Git", "Dotnet")
WRAPPERS = {"library": TOOLS, "direct": (), "git_wrapper": ("Git",), "dotnet_wrapper": ("Dotnet",)}
ALTERNATIVES = {"inline": "inline.cs", "mixed": "mixed.autocs"}
VARIANTS = ("standalone", *WRAPPERS, "compact", *ALTERNATIVES)
XML = "using System.Xml.Linq;"


@cache
def task_block(case, variant):
    source = read(case if variant == "compact" else case.with_suffix(".cs"))
    body = source.removeprefix(XML).lstrip()
    if variant in WRAPPERS:
        # Only the simple space-separated literal arguments in these nine tasks.
        def direct(match):
            tool, literal = match.groups()
            if tool in WRAPPERS[variant]:
                return match.group()
            args = [tool.lower(), *literal.split(" ")]
            return "await CaptureAsync(" + ", ".join(json.dumps(arg) for arg in args) + ")"

        calls = r'await (Git|Dotnet)\("([^"\\]+)"\)'
        body, replaced = re.subn(calls, direct, body)
        if not replaced or replaced != sum(source.count(f"await {tool}(") for tool in TOOLS):
            raise ValueError(f"Unexpected process call syntax in {case}")
    return source.startswith(XML), "{\n" + textwrap.indent(body, "    ") + "\n}"


def program(variant, cases, existing=False):
    if variant in ALTERNATIVES:
        # The hand-edited examples are full programs, outside the subset model.
        source = read(HERE / "projects" / ALTERNATIVES[variant]) + "\n"
        if existing:
            return source[source.index("{\n"):source.rindex("\n}\n") + 3]
        return source
    tasks = [task_block(case, variant) for case in cases]
    blocks = [body for _, body in tasks]
    if existing:
        return "\n\n".join(blocks) + "\n"
    imports = [XML] if any(xml for xml, _ in tasks) else []
    if variant in WRAPPERS:
        imports.append("using static Automate.NET.Hosting.AutomateProcess;")
    if imports:
        blocks.insert(0, "\n".join(imports))
    wrappers = TOOLS if variant == "standalone" else WRAPPERS.get(variant, ())
    used = [name for name in wrappers if any(f"await {name}(" in block for block in blocks)]
    if used:
        call = 'Capture("{tool}", args)' if variant == "standalone" else 'CaptureAsync("{tool}", args.Split(\' \'))'
        blocks.append("\n".join(
            f"static Task<string> {name}(string args) => {call.format(tool=name.lower())};"
            for name in used
        ))
    if variant == "standalone":
        blocks.append(read(HERE / "capture.cs"))
    return "\n\n".join(blocks) + "\n"


def project(variant, version):
    package = "Automate.NET.Hosting" if variant != "standalone" else None
    if variant in ("compact", "mixed"):
        package = "Automate.NET.Build"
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


def model(cases, count, xml_costs):
    """Estimate source sizes for subsets. Only full projects were compiled."""
    data = []
    for size in range(1, len(cases) + 1):
        samples = []
        for selected in itertools.combinations(cases, size):
            costs = {v: count(program(v, selected)) + xml_costs[v] for v in (*WRAPPERS, "compact")}
            existing = {v: count(program(v, selected, existing=True)) for v in ("library", "compact")}
            samples.append({
                "tasks": [path.stem for path in selected],
                "new": costs, "existing": existing,
                "new_savings": 100 * (1 - costs["compact"] / min(costs[v] for v in WRAPPERS)),
                "existing_savings": 100 * (1 - existing["compact"] / existing["library"]),
            })
        data.append({
            "size": size,
            "count": len(samples),
            "direct_beats_wrappers": sum(s["new"]["direct"] < s["new"]["library"] for s in samples),
            "new_median": round(statistics.median(s["new_savings"] for s in samples), 2),
            "existing_median": round(statistics.median(s["existing_savings"] for s in samples), 2),
            "samples": samples,
        })
    return data


def build(work, variant, version, cases):
    folder = work / variant
    folder.mkdir()
    source = folder / ("Program.autocs" if variant in ("compact", "mixed") else "Program.cs")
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

    results, estimates = {}, {}
    print(f"{'Encoding':14} {'Variant':12} {'Source':>7} {'Project':>8} {'Total':>7}")
    for encoding in ENCODINGS:
        tokenizer = tiktoken.get_encoding(encoding)
        rows = results[encoding] = {}
        for name, (source, csproj, _) in projects.items():
            code, xml = (len(tokenizer.encode_ordinary(path.read_text(encoding="utf-8"))) for path in (source, csproj))
            rows[name] = {"source": code, "project": xml, "total": code + xml}
            if name in ALTERNATIVES:
                rows[name]["blocks"] = len(tokenizer.encode_ordinary(program(name, cases, existing=True)))
            print(f"{encoding:14} {name:12} {code:7} {xml:8} {code + xml:7}")
        estimates[encoding] = model(cases, lambda s: len(tokenizer.encode_ordinary(s)),
                                    {k: v["project"] for k, v in rows.items()})
    print("Measured savings for the hand-edited mixed project vs inline C#")
    for encoding, rows in results.items():
        savings = 100 * (1 - rows["mixed"]["total"] / rows["inline"]["total"])
        print(f"{encoding}: {savings:+.2f}%")
    print("Modeled subsets of the original examples only, excluding inline and mixed")
    print("Median savings vs C# with Hosting by subset size (new project / existing helpers)")
    for encoding, groups in estimates.items():
        print(encoding, ", ".join(f"{g['size']}: {g['new_median']:+.2f}% / {g['existing_median']:+.2f}%" for g in groups))
    data = {"workspace": work.name, "version": version, "cases": [p.stem for p in cases],
            "tokens": results, "modeled_subsets": estimates}
    report.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
    print(f"Verified {len(cases)} tasks in {len(projects)} projects. Report: {report}")


if __name__ == "__main__":
    main()
