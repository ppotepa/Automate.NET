"""Profile the verified Git binaries from run.py on an unchanged local checkout."""

import argparse
import json
import os
import statistics
import tempfile
import time
from pathlib import Path

from run import PROJECT, execute, load_cases


def count_launches(path):
    # Count the root processes only. Ignore child commands launched within Git.
    return sum(
        1 for event in map(json.loads, path.read_text(encoding="utf-8").splitlines())
        if event.get("event") == "start" and "/" not in event["sid"]
    )


def profile(binary, name, variants, rounds, temp):
    expected = execute(binary, name, "standalone")
    result = {}
    timings = {key: [] for key in variants}
    for key in variants:
        trace = temp / f"{name}.{key}.trace"
        env = dict(os.environ, GIT_TRACE2_EVENT=str(trace))
        if execute(binary, name, key, env=env) != expected:
            raise RuntimeError(f"{name}/{key} trace run disagrees with standalone C#")
        count = count_launches(trace)
        if not count:
            raise RuntimeError("Git Trace2 did not capture a top-level invocation")
        result[key] = {"launches": count}
    for i in range(rounds):
        start = i % len(variants)
        for key in variants[start:] + variants[:start]:
            before = time.perf_counter_ns()
            output = execute(binary, name, key)
            timings[key].append((time.perf_counter_ns() - before) / 1e6)
            if output != expected:
                raise RuntimeError(f"{name}/{key} changed output during round {i + 1}")
    for key, samples in timings.items():
        result[key]["median_ms"] = round(statistics.median(samples), 2)
        result[key]["samples_ms"] = [round(sample, 2) for sample in samples]
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--artifacts-path", required=True, type=Path)
    parser.add_argument("--rounds", default=5, type=int)
    args = parser.parse_args()
    if args.rounds < 1:
        parser.error("Choose at least one round.")
    root = args.artifacts_path.resolve()
    binary = root / "bin" / PROJECT / "release"
    output = root / "benchmarks" / "git-profile.json"
    cases = load_cases(["git"])
    if not output.parent.is_dir():
        parser.error("Build and verify the Git comparisons with run.py first.")
    results = {}
    os.environ["GIT_OPTIONAL_LOCKS"] = "0"
    with tempfile.TemporaryDirectory(dir=output.parent) as temp:
        for name, case in cases.items():
            results[name] = profile(binary, name, list(case.code), args.rounds, Path(temp))
            print(name, {k: (v["launches"], v["median_ms"]) for k, v in results[name].items()}, flush=True)
    output.write_text(json.dumps(results, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
