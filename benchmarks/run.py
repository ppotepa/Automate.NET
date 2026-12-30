"""Build and run the corpus before counting any source tokens."""

import argparse
import json
import os
import statistics
import subprocess
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import tiktoken

HERE = Path(__file__).resolve().parent
REPO = HERE.parent
CASES = HERE / "cases"
PROJECT = "Automate.NET.Benchmarks"
ENCODINGS = ("o200k_base", "cl100k_base")
VARIANTS = ("standalone", "library", "compact")


def read(path):
    return path.read_text(encoding="utf-8-sig").strip()


def run(*command):
    result = subprocess.run(command, cwd=REPO, capture_output=True, encoding="utf-8", timeout=60)
    if result.returncode:
        raise RuntimeError(f"{command} exited {result.returncode}\n{result.stdout}\n{result.stderr}")
    return result.stdout, result.stderr


def sources(file):
    """Reuse plain C# for every variant until an extension improves this task."""
    name = file.stem
    library = read(file)
    compact = file.with_suffix(".autocs")
    setup = ""
    if compact.exists():
        # Fixtures use simple space-separated literal arguments only. Give C# the same
        # convenience as the extension, including dedicated Git() and Dotnet() helpers.
        tools = [tool for tool in ("Git", "Dotnet") if f"await {tool}(" in library]
        helpers = "\n".join(
            f'static Task<string> {tool}(string args) => Capture("{tool.lower()}", args);'
            for tool in tools
        )
        standalone = f"{library}\n\n{helpers}\n\n{read(HERE / 'capture.cs')}"
        setup = "\n".join(
            f'static async Task<string> {tool}(string args) => '
            f"""await Automate.NET.Hosting.AutomateProcess.CaptureAsync("{tool.lower()}", args.Split(' '));"""
            for tool in tools
        )
        code = dict(standalone=standalone, library=library, compact=read(compact))
    else:
        code = dict.fromkeys(VARIANTS, library)
    script = file.with_suffix(".auto")
    if not script.exists():
        script = REPO / "demo" / f"{name}.auto"
    if script.exists():
        code["auto"] = read(script)
    return code, setup, script


def prepare(directory, compiler, name, code, setup):
    # Each input is a real top-level program. Transpile the unchanged controls too.
    (directory / f"{name}.standalone.cs").write_text(code["standalone"], encoding="utf-8")
    if setup:
        (directory / f"{name}.library.cs").write_text(
            f"{code['library']}\n\n{setup}", encoding="utf-8"
        )
    source = directory / f"{name}.autocs"
    source.write_text(code["compact"], encoding="utf-8")
    run("dotnet", compiler, source, directory / f"{name}.compact.cs")


def normalize(name, output):
    stdout, stderr = output
    if name == "showcase":
        # The four parallel workers can print in any order. Keep everything else exact.
        lines = stdout.splitlines(keepends=True)
        start = lines.index("Headline dimensions, processed with bounded parallelism:\n") + 1
        lines[start:start + 4] = sorted(lines[start:start + 4])
        stdout = "".join(lines)
    return stdout, stderr


def verify(binary, cli, name, setup, script):
    def execute(variant):
        return run(
            "dotnet", "exec", "--runtimeconfig", binary / f"{PROJECT}.runtimeconfig.json",
            "--depsfile", binary / f"{PROJECT}.deps.json", binary / f"{name}.{variant}.dll"
        )

    expected = normalize(name, execute("standalone"))
    for variant in ("library", "compact", "auto"):
        if (variant == "library" and not setup) or (variant == "auto" and not script.exists()):
            continue
        result = run("dotnet", cli, "run", script) if variant == "auto" else execute(variant)
        actual = normalize(name, result)
        if expected != actual:
            raise RuntimeError(f"{name}/{variant} differs from standalone\n{expected!r}\n{actual!r}")


def summarize(counts):
    totals = {key: sum(row[key] for row in counts) for key in VARIANTS}
    return {
        "n": len(counts),
        "tokens": totals,
        "median_savings_pct": {
            base: round(statistics.median(100 * (1 - row["compact"] / row[base]) for row in counts), 2)
            for base in ("standalone", "library")
        },
    }


def report(cases, output):
    results = {}
    lines = ["# Verified token comparisons", "",
             "Savings are per-task medians for .autocs. Positive values mean shorter programs."]
    for name in ENCODINGS:
        encoding = tiktoken.get_encoding(name)

        def count(text):
            return len(encoding.encode_ordinary(text))

        rows = {}
        for case, (code, setup, _) in cases.items():
            rows[case] = {key: count(value) for key, value in code.items()}
            rows[case]["setup"] = count(setup)
        groups = {
            "All": summarize(list(rows.values())),
            "Process": summarize([row for row in rows.values() if row["setup"]]),
            "Control": summarize([row for row in rows.values() if not row["setup"]]),
        }
        results[name] = {"groups": groups, "cases": rows}
        lines.extend(["", f"## {name}", "", "| Group | n | vs standalone | vs library |",
                      "|---|---:|---:|---:|"])
        for group, stats in groups.items():
            median = stats["median_savings_pct"]
            lines.append(f"| {group} | {stats['n']} | {median['standalone']:+.2f}% | {median['library']:+.2f}% |")
        lines.extend(["", "| Task | Standalone | Library | .autocs | .auto | Library setup | vs library |",
                      "|---|---:|---:|---:|---:|---:|---:|"])
        for case, row in rows.items():
            cells = [str(row.get(key, "—")) for key in (*VARIANTS, "auto", "setup")]
            savings = 100 * (1 - row["compact"] / row["library"])
            lines.append(f"| {case} | {' | '.join(cells)} | {savings:+.2f}% |")
        print(name, json.dumps(groups["Process"]))
    (output / "report.json").write_text(json.dumps(results, indent=2) + "\n", encoding="utf-8")
    (output / "report.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"Verified {len(cases)} tasks. Reports in {output}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--artifacts-path", required=True, type=Path)
    parser.add_argument("--compiler", type=Path)
    parser.add_argument("--cli", type=Path)
    args = parser.parse_args()
    root = args.artifacts_path.resolve()
    if root.is_relative_to(REPO):
        parser.error("Choose an artifacts directory outside the checkout.")
    bins = root / "bin"
    compiler = (args.compiler or bins / "Automate.NET.Compiler/release/Automate.NET.Compiler.dll").resolve()
    cli = (args.cli or bins / "Automate.NET.Cli/release/automate.dll").resolve()
    for path in (compiler, cli, cli.parent / "Automate.NET.Hosting.dll"):
        if not path.is_file():
            parser.error(f"Build the solution in Release before benchmarking. Missing {path}")
    output = root / "benchmarks"
    output.mkdir(parents=True, exist_ok=True)
    os.environ.setdefault("TIKTOKEN_CACHE_DIR", str(output / "tiktoken"))
    os.environ["DOTNET_NOLOGO"] = "1"
    os.environ["GIT_OPTIONAL_LOCKS"] = "0"
    cases = {file.stem: sources(file) for file in sorted(CASES.glob("*.cs"))}
    with tempfile.TemporaryDirectory(dir=output) as temp, ThreadPoolExecutor(max_workers=3) as pool:
        print(f"Transpiling {len(cases)} programs...", flush=True)
        jobs = [pool.submit(prepare, Path(temp), compiler, key, code, setup)
                for key, (code, setup, _) in cases.items()]
        for job in jobs:
            job.result()
        subprocess.run(["dotnet", "build", HERE / f"{PROJECT}.csproj", "-c", "Release",
                        "--artifacts-path", root, f"-p:CasesDir={temp}", f"-p:CliDir={cli.parent}",
                        "-m:4", "-v:q"], cwd=REPO, check=True)
        print("Checking outputs...", flush=True)
        binary = bins / PROJECT / "release"
        jobs = [pool.submit(verify, binary, cli, key, setup, script)
                for key, (_, setup, script) in cases.items()]
        for job in jobs:
            job.result()
    report(cases, output)


if __name__ == "__main__":
    main()
