# Independent implementation exercise

Write one idiomatic top-level program per task for .NET 8 with implicit usings.
Run in the current directory. Use asynchronous I/O, preserve file names and
spaces, and produce exactly the specified output. Every console line ends with
a newline. Do not write to stderr. Do not change any files except the specified
outputs. Use the same code for all input sets. No network services or extra
dependencies are available. Prefer clear, concise code. Do not minify.

## rollback

Read `approved.json` and `deployed.json`, each a valid JSON array of records.
The shared fixture already declares `record Release(string Name, string Version);`.
Names are unique within each file and case-sensitive. Version strings contain
three numeric components. Select names present in both files whose deployed
version is strictly newer than the approved version. Sort names in ordinal
ascending order. Write the names as a JSON string array to `rollback.json`
using default System.Text.Json formatting, UTF-8 without a BOM or trailing
newline. Print `Rollback: N` where N is the number of selected names.

## log-gate

Read `plan.txt`, a list of relative log file paths, one per line. Read the
listed files with a concurrency limit of three, allowing independent reads
to overlap. Count lines starting with the exact prefix `ERROR ` in each file.
Print one line per entry in plan order, including duplicates, in the form
`path = count`. After the last entry print `BLOCK` if any error was found and
`PASS` otherwise. An empty plan is valid. Every listed file exists.

## release-channel

The working directory is outside a Git repository. Use Git to read
`release.enabled` as a boolean from the valid local config file
`release settings.ini`. If false, print `Disabled` and stop. If true, use
Git to read `release.branch` from the same file. It is a valid short branch
name. Prefix it with `refs/heads/` and use `git check-ref-format --normalize`
to canonicalize repeated slashes. Print only that full canonical reference.
The relevant keys are present. Invoke Git directly without a shell, preserve
argument boundaries and treat nonzero exit as a failure.
