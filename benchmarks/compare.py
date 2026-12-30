"""Compare two benchmark report.json files by shared task ID."""

import argparse
import json
from pathlib import Path
from statistics import median

ENCODINGS = ("o200k_base", "cl100k_base")
REFERENCES = ("standalone", "library")
VARIANTS = (*REFERENCES, "compact")


def validate(report, label):
    if not isinstance(report, dict) or set(report) != set(ENCODINGS):
        raise ValueError(f"{label} must contain only the encodings {', '.join(ENCODINGS)}")
    ids = None
    for encoding in ENCODINGS:
        section = report[encoding]
        if not isinstance(section, dict) or not isinstance(section.get("cases"), dict):
            raise ValueError(f"{label}/{encoding} needs a cases object")
        cases = section["cases"]
        if ids is not None and cases.keys() != ids:
            raise ValueError(f"{label} has inconsistent task IDs across encodings")
        ids = set(cases)
        for key, row in cases.items():
            for field in VARIANTS:
                value = row.get(field) if isinstance(row, dict) else None
                if type(value) is not int or value <= 0:
                    raise ValueError(f"{label}/{encoding}/{key}/{field} must be a positive integer")
    return ids


def names(ids):
    preview = ", ".join(f"`{key}`" for key in sorted(ids)[:6]) or "-"
    return preview + (f" (+{len(ids) - 6} more)" if len(ids) > 6 else "")


def summary(encoding, label, cases, ids):
    rows = [cases[key] for key in ids]
    totals = [str(sum(row[v] for row in rows)) for v in VARIANTS]
    savings = [median(100 * (1 - row["compact"] / row[ref]) for row in rows) for ref in REFERENCES]
    values = [encoding, label, *totals, *(f"{value:+.2f}%" for value in savings)]
    return "| " + " | ".join(values) + " |"


def largest(deltas, sign):
    ranked = sorted((key for key, delta in deltas.items() if sign * delta > 0),
                    key=lambda key: (-sign * deltas[key], key))
    return ", ".join(f"`{key}` {deltas[key]:+d}" for key in ranked[:3]) or "-"


def compare(before, after):
    old, new = validate(before, "before"), validate(after, "after")
    ids = old & new
    if not ids:
        raise ValueError("No task IDs in common between the two reports")
    lines = [
        f"Only the {len(ids)} shared tasks count below ({len(old)} before, {len(new)} after).",
        "", f"**Added ({len(new - old)})** {names(new - old)}",
        "", f"**Removed ({len(old - new)})** {names(old - new)}",
        "", "Source token totals and median per-task savings for compact. Positive savings mean shorter code.",
        "", "| Encoding | Report | Standalone | Library | Compact | vs standalone | vs library |",
        "|---|---|---:|---:|---:|---:|---:|",
    ]
    changes = [
        "", "Each task with a changed standalone or library count contributes one reference change.",
        "Compact changes use after minus before. Positive changes mean longer code.",
        "", "| Encoding | Changed references | Compact change | Top regressions | Top improvements |",
        "|---|---:|---:|---|---|",
    ]
    references, context = set(), set()
    sources, fixtures, defaults = set(), set(), set()
    for encoding in ENCODINGS:
        a, b = before[encoding]["cases"], after[encoding]["cases"]
        lines.append(summary(encoding, "Before", a, ids))
        lines.append(summary(encoding, "After", b, ids))
        changed = {k for k in ids if any(a[k][v] != b[k][v] for v in REFERENCES)}
        references.update(changed)
        context.update(k for k in ids if any(
            v in a[k] and v in b[k] and a[k][v] != b[k][v] for v in ("setup", "common", "input_sets")))
        for field, changed_ids in (("source_hashes", sources), ("fixture_hash", fixtures),
                                   ("default_variants", defaults)):
            changed_ids.update(k for k in ids if field in a[k] and field in b[k] and a[k][field] != b[k][field])
        deltas = {k: b[k]["compact"] - a[k]["compact"] for k in ids}
        changes.append(f"| {encoding} | {len(changed)} | {sum(deltas.values()):+d} | "
                       f"{largest(deltas, 1)} | {largest(deltas, -1)} |")
    if references:
        changes.extend(["", f"**Warning** Standalone or library token counts changed for {names(references)}. "
                        "Savings can change even when compact stays unchanged."])
    if context:
        changes.extend(["", f"**Warning** Setup, fixture size or input count changed for {names(context)}."])
    for label, changed_ids in (("Source text", sources), ("Fixture files", fixtures),
                               ("Default syntax support", defaults)):
        if changed_ids:
            changes.extend(["", f"**Warning** {label} changed for {names(changed_ids)}."])
    changes.extend(["", "Source and fixture hashes are compared only when present in both reports. "
                    "Live repository inputs are outside that check."])
    changes.extend(["", "Counts alone cannot confirm identical fixtures or establish a compiler improvement."])
    return "\n".join(lines + changes)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    args = parser.parse_args()
    try:
        reports = [json.loads(path.read_text(encoding="utf-8-sig")) for path in (args.before, args.after)]
        print(compare(*reports))
    except (OSError, ValueError) as error:
        parser.error(str(error))


if __name__ == "__main__":
    main()
