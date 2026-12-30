# Token benchmarks

Compare 30 executable programs using the .NET SDK, Git and Python 3.10+.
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
supplies the runtime assemblies for the same build. The runner compiles
the cases as separate top-level C# programs, then executes them against the
same working tree. A nonzero exit, timeout or different stdout/stderr fails
the run. Only line endings and the order of the four parallel rows in
`showcase` are normalized. Avoid edits and commits while the suite runs.
These are trusted local programs, including the .autocs inputs.

The runner writes `benchmarks/report.md` and `benchmarks/report.json` below
the artifacts directory after every successful run. Read results from the
current successful run only.

## Reading the numbers

- Every `cases/<name>.cs` is the C# call site. The 21 controls use exactly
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
