"""Verify behavior before measuring any source. See README.md for the comparison protocol."""

import argparse
import hashlib
import json
import os
import shutil
import statistics
import subprocess
import tempfile
from concurrent.futures import ThreadPoolExecutor
from dataclasses import dataclass, field
from pathlib import Path

import tiktoken

import costs

HERE = Path(__file__).resolve().parent
REPO = HERE.parent
PROJECT = "Automate.NET.Benchmarks"
ENCODINGS = ("o200k_base", "cl100k_base")
VARIANTS = ("standalone", "library", "compact")
DOMAIN_VARIANTS = ("domain", "extended")
PAIR_GROUPS = ("pair", "paircheck")
ARGUMENT_GROUPS = ("argv", "argvcheck")
MANY_GROUPS = ("many", "manycheck")
WORKFLOW_GROUPS = ("workflows", "workflowcheck")
PAIR_IMPORT = "using static Automate.NET.Hosting.AutomateTasks;"


def read(path):
    return path.read_text(encoding="utf-8-sig").strip()


def run(*command, cwd=REPO, env=None):
    result = subprocess.run(command, cwd=cwd, env=env, capture_output=True, encoding="utf-8", timeout=60)
    if result.returncode:
        raise RuntimeError(f"{command} exited {result.returncode}\n{result.stdout}\n{result.stderr}")
    return result.stdout, result.stderr


@dataclass
class Case:
    group: str
    code: dict[str, str]
    helpers: tuple[str, ...] = ()
    script: Path | None = None
    directory: Path | None = None
    setup: str = ""
    support: str = ""
    default_variants: set[str] = field(default_factory=set)

    @property
    def library_setup(self):
        return "\n".join(self.helpers)

    def helpers_for(self, variant):
        shared = variant == "library" or (variant == "compact" and self.group in MANY_GROUPS)
        return self.helpers if shared else ()

    def source(self, variant):
        suffix = "\n".join(self.helpers_for(variant))
        return "\n\n".join(s for s in (self.setup, self.code[variant], suffix, self.support) if s)

    @property
    def compile_library(self):
        # The original controls reuse the identical standalone executable.
        return self.directory is not None or bool(self.library_setup)

    def fixtures(self):
        if self.directory is None:
            return [None]
        extra = sorted(path for path in (self.directory / "more").glob("*") if path.is_dir())
        if self.group in (*WORKFLOW_GROUPS, "outcome") and not extra:
            raise ValueError(f"{self.directory} needs a second input set")
        if self.group in ("brief", "rotation") and len(extra) < 2:
            raise ValueError(f"{self.directory} needs at least three input sets")
        return [self.directory, *extra]


def process_case(library, compact):
    # The Git and .NET comparisons only use simple space-separated literals.
    tools = [tool for tool in ("Git", "Dotnet") if f"await {tool}(" in library]
    helpers = "\n".join(
        f'static Task<string> {tool}(string args) => Capture("{tool.lower()}", args);'
        for tool in tools
    )
    standalone = f"{library}\n\n{helpers}\n\n{read(HERE / 'capture.cs')}"
    setup = tuple(
        f'static async Task<string> {tool}(string args) => '
        f"""await Automate.NET.Hosting.AutomateProcess.CaptureAsync("{tool.lower()}", args.Split(' '));"""
        for tool in tools
    )
    return Case("Process", dict(standalone=standalone, library=library, compact=compact), setup)


def original_case(file):
    name = file.stem
    library = read(file)
    compact = file.with_suffix(".autocs")
    if compact.exists():
        case = process_case(library, read(compact))
    else:
        case = Case("Control", dict.fromkeys(VARIANTS, library))
    script = file.with_suffix(".auto")
    if not script.exists():
        script = REPO / "demo" / f"{name}.auto"
    if script.exists():
        case.code["auto"] = read(script)
        case.script = script
    return case


def scenario(folder):
    if folder.parent.name == "git":
        case = process_case(read(folder / "library.cs"), read(folder / "compact.autocs"))
        case.group = "git"
        case.code["domain"] = read(folder / "domain.cs")
        case.code["extended"] = read(folder / "domain.autocs")
        return case
    if not (folder / "expected.txt").is_file():
        raise ValueError(f"{folder} has no independent expected.txt")
    common = {f.stem: read(f) for f in (folder / "setup.cs", folder / "support.cs") if f.exists()}
    library = read(folder / "library.cs")
    setup = ""
    if folder.parent.name in ARGUMENT_GROUPS:
        standalone = library + "\n\n" + read(HERE / "git-arguments.cs")
        setup = 'static Task<string> Git(params string[] args) => Automate.NET.Hosting.AutomateProcess.CaptureAsync("git", args);'
    elif folder.parent.name in MANY_GROUPS:
        standalone = library + "\n\n" + read(HERE / "git-each.cs")
        setup = read(HERE / "git-each-helper.cs")
    elif folder.parent.name == "outcome":
        body = library.removeprefix("using static Automate.NET.Hosting.AutomateProcess;").lstrip()
        standalone = body + "\n\n" + read(HERE / "run-process.cs")
    else:
        standalone = read(folder / "standalone.cs")
    code = dict(standalone=standalone, library=library, compact=read(folder / "compact.autocs"))
    return Case(folder.parent.name, code, helpers=(setup,) if setup else (), directory=folder, **common)


def load_rotation():
    # Keep the independent first submissions out of the main corpus.
    root = HERE / "briefs" / "rotation"
    return {f"rotation.{task}": scenario(root / task) for task in ("alerts", "stock", "ticket")}


def load_cases(groups, manifest=None):
    selected = None
    if manifest is not None:
        ids = read(manifest).splitlines()
        selected = set(ids)
        if len(ids) != 100 or len(selected) != 100:
            raise ValueError(f"{manifest} must name exactly 100 distinct tasks")
    cases = {}
    for path in sorted((HERE / "cases").glob("*.cs")):
        if selected is not None and path.stem not in selected:
            continue
        if groups and ("Process" if path.with_suffix(".autocs").exists() else "Control") not in groups:
            continue
        cases[path.stem] = original_case(path)
    for path in sorted((HERE / "scenarios").glob("*/*")):
        if path.is_dir() and not path.name.startswith("."):
            key = f"{path.parent.name}.{path.name}"
            if (selected is not None and key not in selected) or (groups and path.parent.name not in groups):
                continue
            if key in cases or not all(p.replace("-", "").isalnum() for p in (path.parent.name, path.name)):
                raise ValueError(f"Bad or duplicate scenario key {key}")
            cases[key] = scenario(path)
    unknown = set(groups) - {case.group for case in cases.values()}
    if unknown:
        raise ValueError(f"Unknown groups: {sorted(unknown)}")
    if selected is not None and (missing := selected - cases.keys()):
        raise ValueError(f"Missing reference tasks: {sorted(missing)}")
    return cases


def fingerprints(case):
    sources = {variant: hashlib.sha256(case.source(variant).encode("utf-8")).hexdigest()
               for variant in case.code}
    result = {"source_hashes": sources}
    if case.directory is not None:
        files = {}
        for fixture in case.fixtures():
            for name in ("input", "expected-files"):
                for path, data in files_under(fixture / name).items():
                    files[(fixture / name / path).relative_to(case.directory).as_posix()] = hashlib.sha256(data).hexdigest()
            expected = fixture / "expected.txt"
            files[expected.relative_to(case.directory).as_posix()] = hashlib.sha256(expected.read_bytes()).hexdigest()
        result["fixture_hash"] = hashlib.sha256(json.dumps(files, sort_keys=True).encode("utf-8")).hexdigest()
    return result


def matches_default(compiler, source, output):
    # Use the same entry point as MSBuild. A zero exit code alone can hide a
    # construct that the translator simply passed through to the C# compiler.
    destination = source.parent / "default" / source.stem
    destination.mkdir(parents=True)
    manifest = destination / "sources.list"
    manifest.write_text(str(source) + "\n", encoding="utf-8")
    result = subprocess.run(["dotnet", compiler, "--batch", manifest, destination],
                            cwd=source.parent, capture_output=True, encoding="utf-8", timeout=60)
    if result.returncode == 1 and "error AUTOCS001:" in result.stderr:
        return False
    if result.returncode:
        raise RuntimeError(f"Default translation failed for {source.name}: {result.stderr}")
    generated = destination / (source.name + ".g.cs")
    if generated.read_bytes() != output.read_bytes():
        raise RuntimeError(f"Default translation differs from verified C# for {source.name}")
    return True


def prepare(directory, compiler, name, case):
    for variant in case.code:
        if variant == "auto" or (variant == "library" and not case.compile_library):
            continue
        output = directory / f"{name}.{variant}.cs"
        if variant in ("compact", "extended"):
            source = output.with_suffix(".autocs")
            source.write_text(case.source(variant), encoding="utf-8")
            if case.group == "rotation":
                flags = []
            elif case.group in PAIR_GROUPS:
                flags = ["--experimental-pair"]
            elif case.group in ARGUMENT_GROUPS:
                flags = ["--experimental-arguments"]
            elif case.group in WORKFLOW_GROUPS:
                flags = ["--experimental-await", "--experimental-pair"]
            elif case.group == "brief":
                flags = ["--experimental-await", "--experimental-pair", "--experimental-arguments"]
            else:
                flags = ["--experimental-await"] if case.directory or variant == "extended" else []
            run("dotnet", compiler, source, output, *flags)
            if matches_default(compiler, source, output):
                case.default_variants.add(variant)
        else:
            output.write_text(case.source(variant), encoding="utf-8")


def normalize(name, output):
    stdout, stderr = output
    if name == "showcase":
        # The four parallel workers can print in any order. Keep everything else exact.
        lines = stdout.splitlines(keepends=True)
        start = lines.index("Headline dimensions, processed with bounded parallelism:\n") + 1
        lines[start:start + 4] = sorted(lines[start:start + 4])
        stdout = "".join(lines)
    return stdout, stderr


def execute(binary, name, variant, cwd=REPO, env=None):
    return run(
        "dotnet", "exec", "--runtimeconfig", binary / f"{PROJECT}.runtimeconfig.json",
        "--depsfile", binary / f"{PROJECT}.deps.json", binary / f"{name}.{variant}.dll", cwd=cwd, env=env
    )


def files_under(directory):
    return {path.relative_to(directory): path.read_bytes()
            for path in directory.rglob("*") if path.is_file()}


def verify(binary, cli, name, case, temp):
    for fixture in case.fixtures():
        verify_fixture(binary, cli, name, case, temp, fixture)


def verify_fixture(binary, cli, name, case, temp, fixture):
    expected = None
    if fixture:
        expected = ((fixture / "expected.txt").read_text(encoding="utf-8-sig"), "")
        inputs = fixture / "input"
        expected_files = files_under(inputs) | files_under(fixture / "expected-files")
        data = "base" if fixture == case.directory else fixture.relative_to(case.directory).as_posix()

    for variant in case.code:
        if variant == "library" and not case.compile_library:
            continue
        cwd = REPO
        if fixture:
            cwd = temp / "runs" / name / variant / data
            cwd.mkdir(parents=True)
            if inputs.is_dir():
                shutil.copytree(inputs, cwd, dirs_exist_ok=True)
        if variant == "auto":
            result = run("dotnet", cli, "run", case.script)
        elif case.group in ARGUMENT_GROUPS + MANY_GROUPS + ("brief", "outcome", "rotation"):
            env = {k: v for k, v in os.environ.items() if not k.startswith("GIT_")}
            env.update(GIT_OPTIONAL_LOCKS="0", GIT_CONFIG_GLOBAL=os.devnull, GIT_CONFIG_NOSYSTEM="1",
                       GIT_CEILING_DIRECTORIES=str(cwd.parent))
            result = execute(binary, name, variant, cwd, env)
        else:
            result = execute(binary, name, variant, cwd)
        actual = normalize(name, result)
        label = f"{name}/{variant}"
        if fixture:
            label += f" ({data})"
            files = files_under(cwd)
            wrong = sorted(str(k) for k in files.keys() | expected_files.keys() if files.get(k) != expected_files.get(k))
            if wrong:
                raise RuntimeError(f"{label} unexpected file changes: {wrong}")
        if expected is None:
            expected = actual
        elif expected != actual:
            raise RuntimeError(f"{label} unexpected output\nexpected: {expected!r}\nactual: {actual!r}")


def savings(counts, candidate, baseline):
    return round(statistics.median(100 * (1 - row[candidate] / row[baseline]) for row in counts), 2)


def summarize(counts):
    totals = {key: sum(row[key] for row in counts) for key in VARIANTS}
    return {
        "n": len(counts),
        "tokens": totals,
        "median_savings_pct": {
            base: savings(counts, "compact", base) for base in ("standalone", "library")
        },
        "library_vs_standalone_pct": savings(counts, "library", "standalone"),
        "shortest_tokens": sum(min(row["compact"], row["library"]) for row in counts),
        "wins": sum(row["compact"] < row["library"] for row in counts),
    }


def domain_comparison(rows):
    counts = [row for row in rows.values() if "domain" in row]
    if not counts:
        return None
    return {
        "n": len(counts),
        "tokens": {variant: sum(row[variant] for row in counts) for variant in (*VARIANTS, *DOMAIN_VARIANTS)},
        "domain_vs_helper_pct": savings(counts, "domain", "library"),
        "extended_vs_domain_pct": savings(counts, "extended", "domain"),
    }


def shared_import_comparison(cases, rows, count):
    results = {}
    for group in PAIR_GROUPS:
        counts = []
        for key, case in cases.items():
            if case.group != group:
                continue
            lines = case.code["library"].splitlines()
            if lines.count(PAIR_IMPORT) != 1:
                raise ValueError(f"{key} needs one explicit comparison import")
            lines.remove(PAIR_IMPORT)
            body = "\n".join(lines).strip()
            rows[key]["library_body"] = count(body)
            counts.append(rows[key])
        if counts:
            results[group] = {
                "n": len(counts),
                "global_import_tokens": count("global " + PAIR_IMPORT),
                "median_body_savings_pct": savings(counts, "compact", "library_body"),
                "body_total": sum(row["library_body"] for row in counts),
            }
    return results


def authoring_comparison(rows, count):
    sources = [values for key, values in rows.items() if key.startswith("brief.")]
    if not sources:
        return {}
    roles = json.loads(read(HERE / "briefs/roles.json"))
    common = read(HERE / "briefs/tasks.md")
    result = {}
    for arm in VARIANTS:
        prompt = count(common + "\n\n" + roles[arm])
        code = sum(row[arm] for row in sources)
        result[arm] = {"brief_and_role": prompt, "source": code, "combined": prompt + code}
    return result


def report(cases, output):
    results = {}
    hashes = {key: fingerprints(case) for key, case in cases.items()}
    fixtures = sum(len(case.fixtures()) for case in cases.values())
    lines = ["# Verified token comparisons", "",
             f"Verified {len(cases)} tasks on {fixtures} input sets. Each task counts once.", "",
             "Savings are per-task medians. Positive values mean shorter programs.",
             "Best is the sum of the cheaper verified source per task (C# with helpers or .autocs)."]
    for name in ENCODINGS:
        encoding = tiktoken.get_encoding(name)

        def count(text):
            return len(encoding.encode_ordinary(text))

        rows = {}
        for key, case in cases.items():
            rows[key] = {variant: count(value) for variant, value in case.code.items()}
            rows[key]["setup"] = count(case.library_setup)
            rows[key]["common"] = count(case.setup) + count(case.support)
            rows[key]["input_sets"] = len(case.fixtures())
            rows[key]["default_variants"] = sorted(case.default_variants)
            rows[key].update(hashes[key])
        groups = {"All": summarize(list(rows.values()))}
        for group in sorted({case.group for case in cases.values()}):
            groups[group] = summarize([rows[k] for k, v in cases.items() if v.group == group])
        results[name] = {"groups": groups, "cases": rows}
        lines.extend(["", f"## {name}", "",
                      "| Group | n | Library vs standalone | .autocs vs standalone | .autocs vs library | Wins | Best |",
                      "|---|---:|---:|---:|---:|---:|---:|"])
        for group, stats in groups.items():
            median = stats["median_savings_pct"]
            lines.append(f"| {group} | {stats['n']} | {stats['library_vs_standalone_pct']:+.2f}% | "
                         f"{median['standalone']:+.2f}% | {median['library']:+.2f}% | "
                         f"{stats['wins']} | {stats['shortest_tokens']} |")
            print(name, group, stats["n"], median)
        if all(case.group == "rotation" for case in cases.values()):
            lines.extend(["", "Rotation uses the default translator. The CLI experiments row repeats "
                          "the same programs without enabling any flags. Changes include differences in coding style."])
        results[name]["profiles"] = costs.profiles(cases, rows, count)
        lines.extend(costs.markdown(results[name]["profiles"]))
        authoring = authoring_comparison(rows, count)
        if authoring:
            results[name]["authoring"] = authoring
            lines.extend(["", "### Independent submissions", "",
                          "One shared brief plus one role per author. These are document tokens only.",
                          "The comparison excludes tools, conversation history, API references and reasoning.", "",
                          "| Variant | Brief and role | Source | Combined |", "|---|---:|---:|---:|"])
            for arm, values in authoring.items():
                lines.append(f"| {arm} | {values['brief_and_role']} | {values['source']} | {values['combined']} |")
        imports = shared_import_comparison(cases, rows, count)
        if imports:
            results[name]["shared_imports"] = imports
            lines.extend(["", "### Pair bindings with a project-wide C# import", "",
                          "| Group | n | C# body tokens | One global import | .autocs vs C# body |",
                          "|---|---:|---:|---:|---:|"])
            for group, values in imports.items():
                lines.append(f"| {group} | {values['n']} | {values['body_total']} | "
                             f"{values['global_import_tokens']} | {values['median_body_savings_pct']:+.2f}% |")
                print(name, group, "shared import", values)
        comparison = domain_comparison(rows)
        if comparison:
            results[name]["domain"] = comparison
            print(name, "domain", comparison)
            lines.extend(["", "### Domain API comparison", "",
                          f"Median change from Git helper to C# snapshot: {comparison['domain_vs_helper_pct']:+.2f}%. "
                          f"From C# snapshot to the same API with await binding: {comparison['extended_vs_domain_pct']:+.2f}%.",
                          "", "| Task | Standalone | Git helper | Process binding | Snapshot C# | Snapshot .autocs |",
                          "|---|---:|---:|---:|---:|---:|"])
            for key, row in rows.items():
                if "domain" in row:
                    cells = " | ".join(str(row[k]) for k in (*VARIANTS, *DOMAIN_VARIANTS))
                    lines.append(f"| {key} | {cells} |")
        lines.extend(["", "### All tasks"])
        lines.extend(["", "| Task | Standalone | Library | .autocs | .auto | Library setup | Common fixture | vs library |",
                      "|---|---:|---:|---:|---:|---:|---:|---:|"])
        for key, row in rows.items():
            cells = [str(row.get(k, "—")) for k in (*VARIANTS, "auto", "setup", "common")]
            savings = 100 * (1 - row["compact"] / row["library"])
            lines.append(f"| {key} | {' | '.join(cells)} | {savings:+.2f}% |")
    (output / "report.json").write_text(json.dumps(results, indent=2) + "\n", encoding="utf-8")
    (output / "report.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"Verified {len(cases)} tasks on {fixtures} input sets. Reports in {output}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--artifacts-path", required=True, type=Path)
    parser.add_argument("--compiler", type=Path)
    parser.add_argument("--cli", type=Path)
    parser.add_argument("--git-library", type=Path)
    selection = parser.add_mutually_exclusive_group()
    selection.add_argument("--group", action="append", default=[], help="Select a category. Repeat for multiple categories.")
    selection.add_argument("--reference", action="store_true", help="Run the original 100 tasks listed in reference.txt.")
    selection.add_argument("--rotation", action="store_true", help="Run the independent rotating-author exercise without CLI experiments.")
    args = parser.parse_args()
    root = args.artifacts_path.resolve()
    if root.is_relative_to(REPO):
        parser.error("Choose an artifacts directory outside the checkout.")
    bins = root / "bin"
    compiler = (args.compiler or bins / "Automate.NET.Compiler/release/Automate.NET.Compiler.dll").resolve()
    cli = (args.cli or bins / "Automate.NET.Cli/release/automate.dll").resolve()
    subset = "rotation" if args.rotation else "reference" if args.reference else "filtered" if args.group else ""
    output = root / "benchmarks" / subset
    output.mkdir(parents=True, exist_ok=True)
    for artifact in ("report.md", "report.json"):
        (output / artifact).unlink(missing_ok=True)
    for path in (compiler, cli, cli.parent / "Automate.NET.Hosting.dll"):
        if not path.is_file():
            parser.error(f"Build the solution in Release before benchmarking. Missing {path}")
    os.environ.setdefault("TIKTOKEN_CACHE_DIR", str(root / "benchmarks" / "tiktoken"))
    os.environ["DOTNET_NOLOGO"] = "1"
    os.environ["GIT_OPTIONAL_LOCKS"] = "0"
    if args.rotation:
        cases = load_rotation()
    else:
        cases = load_cases(args.group, HERE / "reference.txt" if args.reference else None)
    references = []
    if any("domain" in case.code for case in cases.values()):
        git = (args.git_library or bins / "Automate.NET.Git/release/Automate.NET.Git.dll").resolve()
        if not git.is_file():
            parser.error(f"Build the Git library in Release before benchmarking. Missing {git}")
        references.append(f"-p:GitLibrary={git}")
    with tempfile.TemporaryDirectory(dir=output) as temp, ThreadPoolExecutor(max_workers=3) as pool:
        print(f"Transpiling {len(cases)} programs...", flush=True)
        jobs = [pool.submit(prepare, Path(temp), compiler, key, case) for key, case in cases.items()]
        for job in jobs:
            job.result()
        subprocess.run(["dotnet", "build", HERE / f"{PROJECT}.csproj", "-c", "Release",
                        "--artifacts-path", root, f"-p:CasesDir={temp}", f"-p:CliDir={cli.parent}",
                        *references, "-m:4", "-v:q"], cwd=REPO, check=True)
        print("Checking outputs...", flush=True)
        binary = bins / PROJECT / "release"
        jobs = [pool.submit(verify, binary, cli, key, case, Path(temp)) for key, case in cases.items()]
        for job in jobs:
            job.result()
    report(cases, output)


if __name__ == "__main__":
    main()
