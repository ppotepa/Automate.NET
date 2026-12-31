# Token benchmarks

Compare executable programs using the .NET SDK, Git and Python 3.10+.
Run from an unchanged Git checkout with at least one commit. Use a virtual
environment and a dedicated artifacts directory **outside** the checkout.
The first run downloads the two tokenizer vocabularies. To work offline, set
`TIKTOKEN_CACHE_DIR` to a populated cache.

```sh
python -m pip install -r benchmarks/requirements.txt
dotnet build Automate.NET.sln -c Release --artifacts-path "$ARTIFACTS"
python -B benchmarks/run.py --artifacts-path "$ARTIFACTS"
```

The runner expects the Release compiler and CLI from that build. Override
their DLL paths with `--compiler` and `--cli` if needed. The CLI directory
supplies the runtime assemblies for the same build. Use `--git-library` to
override the Git package's DLL path. The runner compiles
the cases as separate top-level C# programs, then executes them against the
same working tree. A nonzero exit, timeout or different stdout/stderr fails
the run. Only line endings and the order of the four parallel rows in
`showcase` are normalized. Avoid edits and commits while the suite runs.
These are trusted local programs, including the .autocs inputs.

The runner writes `benchmarks/report.md` and `benchmarks/report.json` below
the artifacts directory after every successful run. Read results from the
current successful run only. Add `--group json --group http` to run a
subset and write to `benchmarks/filtered/` without replacing the full report.

## Checking C# compatibility

After the Release build, run
`python -B benchmarks/compatibility.py --artifacts-path "$ARTIFACTS"`.
This copies tracked C# files under `src/`, `tests/` and `samples/` into a
temporary project as `.autocs`. A final `// :=` comment forces the translator
to scan the text. The check runs the same batch entry point as MSBuild with
Debug and Release symbols. It verifies the generated `#line` directive and
compares the remaining bytes, including line endings, apart from a UTF-8 BOM.
This tests preservation of ordinary C# in this corpus. The separate solution
build and local package tests exercise compilation.

## Comparing revisions

Use the same build configuration and a clean checkout at each revision.
Keep the earlier report in a separate artifacts directory.

```sh
python -B benchmarks/run.py --artifacts-path "$ARTIFACTS" --reference
python -B benchmarks/compare.py "$BEFORE/benchmarks/reference/report.json" "$ARTIFACTS/benchmarks/reference/report.json"
```

`--reference` selects the first 100 task IDs in `reference.txt`. It cannot
be combined with `--group`. The selection pins IDs, not implementations.
The comparator accepts full and filtered reports too. It recomputes totals
and medians for shared IDs, lists additions and removals separately and flags
changes in the C# baselines or support for the default grammar.
The compact column includes CLI experiments. See the profile tables in
each report for results with the default build package.

New reports record SHA-256 hashes of the assembled sources after the same
normalization as the runner. Isolated scenarios also record a hash of
relative paths and exact bytes under `input/`, `expected-files/` and
`expected.txt` across all input sets. Git checks out text inputs and
expected console output with LF on both platforms. Expected disk output
keeps its exact bytes. When comparing an older checkout, check line endings
before interpreting a changed fixture hash. Live Git and SDK inputs, package versions and the
toolchain are outside these hashes. Older reports allow count comparisons
only where these fields are missing.

## Contributing an isolated scenario

Put each case in `scenarios/<group>/<name>/`. Use a self-contained top-level
`standalone.cs`, a concise `library.cs` and a `compact.autocs` with the same
behavior. Include imports in the measured sources. Put expected stdout,
including its final newline if any, in `expected.txt`. A successful run
must produce no stderr. The runner compiles all three variants independently
and starts each in its own empty directory populated from `input/`.
It prepends optional `setup.cs` and appends optional `support.cs` verbatim
to every variant. Reserve those for common fixtures such as DTOs or offline
HTTP handlers. Their token cost appears in the report.

For isolated scenarios, every file in `input/` must remain byte-for-byte
unchanged unless replaced in `expected-files/`. Place the exact bytes of
new or changed files at the corresponding paths in `expected-files/`. Git
preserves their line endings. A missing output, extra file or unintended
edit fails the run, even if a program prints the correct answer.

Add additional inputs under `more/<name>/`, each with its own `expected.txt`
and optional `input/` and `expected-files/`. The runner compiles each program
once and executes it in a fresh directory per input set. Token counts are
per program. Both `workflows` and `workflowcheck` require multiple input
sets and enable the existing await and pair experiments together.

The original 30 cases run in the repository. The JSON, HTTP and holdout cases test
`--experimental-await` in the compiler. This opt-in shorthand allows a
single-line binding to a .NET awaitable without adding knowledge of the API
to the parser. The five `holdout` cases were designed separately before the
first measurement and run after the JSON and HTTP comparisons were recorded.
They now serve as regression cases.

## Git comparisons

The `git` scenarios are the exception to the fixed inputs rule. They read
the current checkout and compare all variants against the BCL program.
The runner constructs standalone C# from the task's `library.cs` and the
same BCL process helper as in the original suite. The other four programs
use a short C# command helper, process bindings, a typed C# snapshot and
the same snapshot in `.autocs`. The latter two appear in the separate
domain comparison. The main table remains comparable with earlier runs.

After a successful suite, run `python -B benchmarks/profile_git.py --artifacts-path "$ARTIFACTS" --rounds 10`
on the same revision. The script counts top-level Git invocations via a
separate Trace2 run, rotates the five variants, checks every result and
writes raw samples and medians to `benchmarks/git-profile.json` under the
artifacts directory. Timings include startup of a fresh .NET process.
Keep the machine quiet for timing comparisons. Small timing differences
are sensitive to load. Token counts are independent of timings.

## Variable arguments

The six `argv` and four `argvcheck` tasks run in separate directories outside
the repository. The runner ignores global and system Git configuration and
limits repository discovery. These cases use the standalone compiler's
`--experimental-arguments` option. Both C# baselines accept a separate
string for each argument. The runner appends `git-arguments.cs` to the C#
call site for a standalone BCL program. The library comparison uses
`Git(params string[] args)` and counts the shared helper separately.

## Commands with nonzero exits

Run `--group outcome` to compare a release scan, tag validation, reading
optional configuration and comparing database schemas. Each task uses two
isolated input sets. Standalone C# replaces the static hosting import with
[`run-process.cs`](run-process.cs) for the exit code and both untrimmed
streams. C# and extended C# call the same `AutomateProcess.RunAsync` method.
Each extended program uses the CLI await experiment. The default grammar
uses the C# call directly. The runner checks the application output for
expected negative results, missing files and invalid configuration.

## Repeated process calls

The `many` and `manycheck` tasks run a limited number of Git processes at
once and collect their output in input order. The standalone programs include
[`git-each.cs`](git-each.cs). The other two variants share
[`git-each-helper.cs`](git-each-helper.cs), which combines `MapAsync` and
`CaptureAsync`. That helper appears once in the setup column. Both use the
same argument arrays. The extended version shortens the call using the
existing await experiment. The proposed `map` syntax in the roadmap was
discarded before compilation and is excluded from all verified totals.

## Parallel operations

Run `--group pair --group paircheck` to reproduce the six initial comparisons
and four independently written checks. The C# helper uses `BothAsync` via
a static import. The compiler flag `--experimental-pair` supplies the fully
qualified call. The report also counts the C# body without the per-file
import and shows the one-time cost of a global import separately. Use the
body comparison to decide whether the syntax pays off in a larger project.

## Independent implementations

The `brief` group uses [one assignment](briefs/tasks.md) and
[three roles](briefs/roles.json). Each author wrote all three programs for
one role in a separate checkout without viewing the test inputs or other
submissions. The extended arm could use all three standalone compiler flags.
The first submissions were frozen before compilation. All nine passed three
input sets each on Windows and Linux without repairs.

Run `--group brief` to check the submissions. The separate authoring table
counts the assignment and the corresponding role text once per author,
plus the source of the three programs. It does not measure total agent cost.
The participants already knew this project and each role had a different
author. These tasks illustrate the effect of implementation choices.

The [second exercise](briefs/rotation/README.md) rotates the authors and
uses the default grammar. Run it with `--rotation`. The three fresh tasks,
nine original input sets and one additional sorting check go to
`benchmarks/rotation/` in the artifacts directory.
They stay separate from the main and reference suites.

## Measuring a complete project

After packing the solution, run `python -B benchmarks/project_compare.py --feed "$FEED" --artifacts-path "$ARTIFACTS"`.
The script combines nine process tasks into a single program per
implementation. Each task occupies its own block. The BCL program includes
process handling once. The other projects use Hosting or the default Build
package from the local feed. All eight projects must compile, exit
successfully and emit identical stdout and stderr. The unit tests also
compare the 20 literal command calls in source order. The wrappers assume
simple space-separated arguments and the .NET invocations use a single flag.
The projects and `project-compare/report.json` remain under the supplied
artifacts directory.

| Source plus project XML | `o200k_base` | `cl100k_base` |
|---|---:|---:|
| Standalone C# with BCL process handling | 774 | 746 |
| C# with Git and .NET wrappers | 703 | 680 |
| C# with direct calls to `CaptureAsync` | 778 | 755 |
| C# with a Git wrapper and direct .NET calls | 702 | 679 |
| C# with a .NET wrapper and direct Git calls | 779 | 756 |
| Default bindings for every call | 624 | 601 |
| [C# with inline awaits and shorter wrappers](projects/inline.cs) | 624 | 600 |
| [Inline C# with selected bindings](projects/mixed.autocs) | 601 | 577 |

The original two-wrapper comparison gives 11.24% savings on `o200k_base`.
Using the cheapest of the four original Hosting choices gives 11.11%.
The last two rows are a follow-up after reviewing the first results.
Both allow inline expressions. For instance, six Git calls can go directly
into `string.Join` without naming each result. The mixed source saves
3.69% and 3.83% over the revised C# on the two tokenizers. This compares
coding choices for nine familiar tasks, without a new holdout.

### Modeling existing projects

The report's `modeled_subsets` covers the 511 nonempty subsets of these
nine tasks in their original order. Only the full programs above were
executed. For new projects the model includes XML and only the imports
and helpers in use. It picks the shortest of the four original Hosting
choices for each subset. For existing projects it counts only the added
blocks, assuming the package, imports and both wrappers are already available.
The two hand-edited programs stay outside this model.

| Tasks per subset | Subsets | New project | Existing project |
|---|---:|---:|---:|
| 1 | 9 | 13.64% | 5.00% |
| 3 | 84 | 14.44% | 5.04% |
| 6 | 84 | 12.19% | 5.02% |
| 9 | 1 | 11.11% | 5.03% |

These are median savings on `o200k_base`. The subsets overlap heavily.
Direct calls were shorter than two wrappers on eight of nine individual
tasks. With both wrappers already present, the nine original C# blocks
cost 557 tokens and the bindings cost 529. Counting only the blocks from
the two hand-edited programs gives 485 versus 479. The latter comparison
keeps the exact mixed source, including its one direct call to `CaptureAsync`.

## Measuring project builds

After packing the solution to a clean local feed, run this in PowerShell 7
with absolute paths to the feed and a separate output directory.

```powershell
./benchmarks/Measure-AutoCsBuild.ps1 -Feed $feed -ArtifactsPath $output -Sizes 1,10,30 -Repetitions 3
```

Each project contains nested sources with the same leaf name. The script
warms the toolchain, rotates project sizes and times three builds per project.
The first starts with a restored project, the second makes no edits, and the
third changes one byte while preserving the original modification time.
Restore and execution are outside the measured interval. Every trial checks
the program output and counts translator and C# compiler launches from the
normal MSBuild log. Keep the logs, `timings.csv` and `summary.csv` together.
Compare runs on the same host and SDK. The script also recognizes the older
translator that launched one process per source file.

## Reading the numbers

The first table uses every candidate with its required CLI flags. The default
comparison also translates each candidate with the package's `--batch` entry
point and no experimental options. Matching generated C# can reuse the verified
executable. A rejected candidate falls back to the verified C# program with
helpers. Unexpected errors or a different successful translation stop the run.
In the initial 100 tasks, 37 compact sources worked without flags, of which
22 were identical to the C# helper source. The other 63 used that fallback.

The shared setup column counts each helper definition once across the selected
programs. This models reuse across a collection of separate programs. The
shortest-body table makes an optimistic choice after measuring each task.
It allows the BCL, helper and typed Git alternatives in C# and adds the
eligible extensions on the other side. Neither table includes project XML.

- Every original `cases/<name>.cs` is the C# call site. The 21 controls use exactly
  that source for standalone C#, library C# and .autocs. The runner compiles
  both the original and the transpiler output. The library reuses the original.
- Nine process cases also have `cases/<name>.autocs`. Standalone C# includes
  the required local helpers and the complete BCL implementation in
  `capture.cs`. The library variant uses the same process API as .autocs
  through small `Git("log ...")` and `Dotnet("--version")` helpers.
  Their one-time source cost appears under **Library setup**. These benchmark
  helpers split simple literal arguments on spaces. They are unsuitable for
  quoted, empty or user-provided arguments.
- The 12 original comparisons additionally run `cases/<name>.auto` or the
  corresponding existing script under `demo/`. The native process fixture
  trims captured output to match the public capture API.
- Both `o200k_base` and `cl100k_base` count UTF-8 input after removing a
  possible BOM, normalizing line endings to LF and stripping outer whitespace.
  Generated C#, compiler scaffolding, installation, prompts and repairs are
  excluded. The comparison measures source length on successful fixture
  inputs. Runtime policy and error behavior belong to the test suite.

Savings are `100 × (1 − compact / baseline)` for each task. Compare the
**Process** median with the 10% language admission threshold against library
C#. The **All** median also includes the unchanged controls, which have zero
savings. Negative values denote longer source. Neither the number of cases
nor the sum of their tokens alone proves a reduction in agent cost.
