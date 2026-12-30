# `automate` CLI output

Run `automate --help` to see the available commands.

## Inputs

`run`, `check`, `format`, `plan`, and `explain` accept one of:

- a script file: `automate run script.auto`;
- a project: a directory containing `automate.json`, or the `automate.json` path itself
  (`automate run demo`); with no argument, `automate.json` in the current directory;
- an inline script: `automate run "SAY \"hi\"."`; with no argument and no
  `automate.json`, the script is read from standard input.

## Projects and `sources`

A project is compiled as one program. `automate` reads every file listed in
`automate.json` and composes them: the files in `sources` come first, in manifest
order, and the `entry` file comes last (listing the entry in `sources` too is
harmless; each file is used once). Files are joined with a newline, so a
statement or a trailing comment cannot run into the next file.

Because the files form one program, definitions and records from any source
file are visible to the entry, top-level variables are shared, and a source
file's top-level statements run before the entry's:

```text
automate.json   { "entry": "main.auto", "sources": ["lib.auto"], "modules": { "standard": "1.0.0" } }
lib.auto    DEFINE FUNCTION SHOUT, WHAT [v] AS TEXT, RETURNING TEXT, DO TRANSFORM [v] USING UPPER INTO [u]. RETURN [u]. END FUNCTION.
main.auto   SHOUT "from lib" INTO [x]. SAY [x].

> automate run .
FROM LIB
```

`run`, `check`, `plan`, and `explain` use the composed program. `format`
formats each file on its own; when a project has more than one file, each
file's output starts with a `# file: <path relative to automate.json>` comment.

## Diagnostics

Diagnostics go to stderr, one per line, in compiler style:

```text
<file>(<line>,<column>): CODE: message
```

Lines and columns are 1-based. For a project, the location is mapped back to
the source file that contains it (paths are relative to the current
directory); a single script uses the path as given; inline and stdin scripts
use `<inline>`. Parse and binding diagnostics are always located; a runtime
diagnostic is located when the engine reports the failing position and
otherwise prints `CODE: message`. A runtime failure is located at the
innermost statement or stage that failed.

Binding warnings follow the errors and carry a `warning` marker; they do not
make `automate check` fail:

```text
main.auto(4,1): warning AUTO-BIND-244: FOR EACH ..., COLLECT INTO [ys] has no YIELD; the list is always empty.
```

When binding cannot choose an overload, the per-candidate reasons are listed
underneath, indented, up to eight lines followed by `... and N more`:

```text
main.auto(2,1): AUTO-BIND-010: No overload of SAY matches this sentence.
    SAY(WHAT:Boolean:One): cannot bind WHAT value to Boolean
    SAY(WHAT:String:One): too many role values
```

`check` prints `OK` or `FAILED` on stdout. An unsuccessful check or run returns
exit code 1. Invalid arguments or an unreadable project return 2. A successful
command returns 0. For `plan` and `explain`, a zero exit code means the JSON
was produced. Inspect `Success` or `plan.Success` respectively to determine
whether the script passed analysis.

## Output of `run`

File and project runs print only the program's own output, such as `SAY`.
Inline and stdin scripts also print the final pipeline value, so
`automate run "GET NOW."` shows the time, unless the last top-level statement is a
pipeline ending in `SAY`, which has already printed it: `automate run "SAY \"hi\"."`
prints `hi` once. Non-text values are printed as indented JSON.

## Verbosity

The default output is intentionally quiet: program output goes to stdout and
errors go to stderr. Add verbosity only when inspecting execution:

- `-v` prints run start/completion summaries.
- `-vv` adds stage progress.
- `-vvv` adds selected implementation metadata and timing details.

The flags can appear before or after the command. `-v`, `-vv`, and `-vvv` are
monotonic, so the most detailed flag wins.

## Color

`--color auto` is the default. It uses ANSI colors only when stderr is an
interactive terminal and honors `NO_COLOR`. `--color always` is useful for a
terminal wrapper; `--color never` is useful for logs and snapshot tests.

Green means successful progress, red means failure, yellow means handled
warning/failure, cyan means active progress, and gray is low-priority detail.
Automate.NET program output is never decorated by the renderer.
