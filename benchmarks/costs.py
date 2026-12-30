"""Source cost models over programs that passed the same execution checks."""

from statistics import median


def compare(reference, candidate):
    pairs = list(zip(reference, candidate, strict=True))
    total = sum(candidate)
    return {
        "n": len(pairs),
        "body_tokens": total,
        "total_savings_pct": round(100 * (1 - total / sum(reference)), 2),
        "median_savings_pct": round(median(100 * (1 - b / a) for a, b in pairs), 2),
        "wins": sum(b < a for a, b in pairs),
        "ties": sum(b == a for a, b in pairs),
        "losses": sum(b > a for a, b in pairs),
    }


def profiles(cases, rows, count):
    # Unsupported experiments fall back to their compiled C# library program.
    models = {
        "C# with helpers": ["library"] * len(cases),
        "Default project": ["compact" if "compact" in case.default_variants else "library" for case in cases.values()],
        "CLI experiments": ["compact"] * len(cases),
    }
    reference = [rows[key]["library"] for key in cases]
    fixed = {}
    for name, selections in models.items():
        bodies = []
        helpers = set()
        for (key, case), variant in zip(cases.items(), selections, strict=True):
            bodies.append(rows[key][variant])
            helpers.update(case.helpers_for(variant))
        setup = sum(count(helper) for helper in sorted(helpers))
        fixed[name] = dict(compare(reference, bodies), shared_setup=setup, with_setup=sum(bodies) + setup)

    # These are lower bounds among the submitted bodies, computed after measurement.
    # A C# user can choose the BCL, a reusable helper or a domain library.
    csharp, default, experiments = [], [], []
    for key, case in cases.items():
        row = rows[key]
        best = min(row[v] for v in ("standalone", "library", "domain") if v in row)
        csharp.append(best)
        default.append(min([best] + [row[v] for v in case.default_variants]))
        experiments.append(min(best, row["compact"], row.get("extended", best)))
    shortest = {name: compare(csharp, values) for name, values in (
        ("C#", csharp), ("Default project", default), ("CLI experiments", experiments)
    )}
    return {
        "default_matches": sum("compact" in case.default_variants for case in cases.values()),
        "fixed": fixed,
        "shortest": shortest,
    }


def markdown(data):
    lines = ["", "### Default grammar and experiments", "",
             f"The default translator matched the verified compact program on {data['default_matches']} tasks. "
             "Other tasks use their verified C# helper version in the default project.",
             "Changes compare the measured bodies against C# with helpers. Setup counts each distinct helper once.", "",
             "| Selection | Bodies | Shared setup | With setup | Median | Wins / ties / losses |",
             "|---|---:|---:|---:|---:|---:|"]
    for name, values in data["fixed"].items():
        lines.append(f"| {name} | {values['body_tokens']} | {values['shared_setup']} | {values['with_setup']} | "
                     f"{values['median_savings_pct']:+.2f}% | {values['wins']} / {values['ties']} / {values['losses']} |")
    lines.extend(["", "### Shortest verified bodies", "",
                  "This retrospective selection includes the BCL and any typed Git alternative on both sides. "
                  "It excludes shared setup, project metadata and fixtures.", "",
                  "| Selection | Tokens | Aggregate savings vs shortest C# | Shorter tasks |",
                  "|---|---:|---:|---:|"])
    for name, values in data["shortest"].items():
        lines.append(f"| {name} | {values['body_tokens']} | {values['total_savings_pct']:+.2f}% | {values['wins']} |")
    return lines
