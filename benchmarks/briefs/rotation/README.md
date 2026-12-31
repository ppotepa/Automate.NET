# Rotating authors

This exercise has its own report. Run `python -B benchmarks/run.py --rotation --artifacts-path "$ARTIFACTS"`
after a Release build. The default 104 programs and the fixed 100 stay unchanged.

Three authors worked in separate sessions, each writing one program for each
role. They received task descriptions and relevant API signatures without
the fixtures or other submissions. Inputs, expected output and assignments
were fixed before distribution. The table shows which author wrote each file.

| Task | standalone.cs | library.cs | compact.autocs |
|---|---|---|---|
| alerts | A | B | C |
| stock | C | A | B |
| ticket | B | C | A |

Use top-level .NET 8 programs, implicit usings and asynchronous I/O. The
standalone role uses the BCL. Both other roles can also use Hosting. The
extended role uses the default translator, without experimental switches.
Use one program per task for all three input sets. Only the specified file
may change. Console output ends each printed line with a newline.

## Tasks

- **alerts** reads `alerts.txt`, trims each line, drops empty lines and
  duplicates, and prints one value per line in ordinal order. Case matters.
  An empty result produces zero bytes. Some inputs contain intentional
  whitespace, including at the ends of lines.
- **stock** reads `stock.json`, an array of records with string `Sku`
  and integer `Stock` and `Reserved`. Write the SKUs for which reservations
  exceed stock to `reorder.json`. Order by descending shortage, then ordinal
  SKU. Use default System.Text.Json formatting and UTF-8 without a BOM or
  final newline. Print the number of selected SKUs.
- **ticket** uses Git to read `issue.team`, `issue.number` and
  `issue.urgent` in that order from `issue settings.ini`. Run three
  separate `git config --file` commands without a shell. Read the last
  setting with `--type=bool`. Preserve the issue number as text and print
  `TEAM #NUMBER urgent` or `TEAM #NUMBER normal`. Treat a nonzero exit as a
  failure. The supplied files have all three keys.

## Interpretation

Before the submissions, we expected alerts to need no extension and a
JSON library to save code over the BCL. We expected C# helpers to narrow
the advantage of the Git bindings. All nine first submissions passed three
input sets each without repair.

Review found that equal shortages already appeared in the expected order
in the frozen inputs. The later `stock/more/ordinal` case reverses that order
and checks uppercase before lowercase. It is an additional check of the
unchanged submissions. The resulting run covers ten input sets in all.

A separate Linux probe removed the `issue.urgent` key after submission.
All three programs stopped without writing a ticket. Standalone C# returned
exit code 1. Both Hosting programs propagated an unhandled exception. Their
failure diagnostics and exit codes differ. The timed exercise did not
specify identical failure reporting and the probe is outside the token report.

| Task, o200k_base | BCL | C# with Hosting available | Default .autocs |
|---|---:|---:|---:|
| alerts | 65 | 67 | 64 |
| stock | 132 | 119 | 133 |
| ticket | 302 | 119 | 92 |
| Total | 499 | 305 | 289 |

Only `ticket` uses new syntax. The other two extended submissions are
ordinary C#. The 4.48% median improvement over the library comes entirely
from a line break in `alerts`. The stock submission adds a null check even
though `AutomateJson.ReadAsync` rejects a null result. This illustrates
author choices and API familiarity. Each author wrote only one variant
per task. Rotation balances roles but cannot isolate syntax on its own.

The sources are the first submissions, including their formatting. The
runner normalizes outer whitespace and line endings for token counting.
One author asked whether process capture trims stdout and throws on
nonzero exit. The coordinator confirmed it before submission. The source
totals exclude this exchange, instructions, tool use and review. This
exercise does not measure total agent cost.
