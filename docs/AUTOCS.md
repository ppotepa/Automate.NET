# Experimental C# process bindings

The preview lets a trusted .NET 8 project mix ordinary C# with a small extension for capturing process output. Use the existing [script language](LANGUAGE.md) for workflows that need an inspectable plan and capability checks.

## Run the sample

From the repository root with Git on the path, run `dotnet run --project samples/repo-pulse-csharp`. The [sample](../samples/repo-pulse-csharp/Program.autocs) reads six values from the local Git history. It references the compiler and host directly so it can run before a package has been published.

## Use a local package

Build the feed from the repository root. Choose an absolute directory for `FEED` outside the repository. This example uses a POSIX shell.

```sh
dotnet pack Automate.NET.sln -c Release -o "$FEED"
```

Add the local feed to the consuming project's NuGet sources alongside nuget.org. Reference the version of `Automate.NET.Build` from that feed. The version is set by [Directory.Build.props](../Directory.Build.props). For the current development package, add this item to a .NET 8 console project.

```xml
<ItemGroup>
  <PackageReference Include="Automate.NET.Build" Version="0.2.0-alpha.2" />
</ItemGroup>
```

Replace the template's top-level `Program.cs` with `Program.autocs` and run `dotnet run`. Keep ordinary classes in `.cs` files. Standard C# rules apply, including the limit of one top-level entry point.

```autocs
version := $dotnet --version;
System.Console.WriteLine(version);
```

## Binding semantics

Each binding occupies its own line. Use a new local identifier, `:=`, a dollar sign immediately followed by the executable, optional space-separated literal arguments and a final semicolon. Leading indentation and a trailing `//` comment are allowed. The binding is valid in a top-level program or an async context where an awaited local declaration is valid.

```autocs
summary := $git log -1 "--format=%h %s";
```

This translates to an ordinary awaited local declaration.

```csharp
var summary = await global::Automate.NET.Hosting.AutomateProcess.CaptureAsync("git", "log", "-1", "--format=%h %s");
```

- Arguments go directly to the process argument list. A quoted argument uses standard C# double-quoted string escapes. Use `""` for an empty argument and quote paths containing spaces.
- Bare arguments are literal text. Shell expansion, pipelines, redirection, interpolation, inline expressions, multiline commands and implicit parallelism are unavailable. In a project build, use the C# API for dynamic values.
- The result is a string with leading and trailing whitespace removed. A missing executable raises `AUTO-PROC-002`. A nonzero exit raises `AUTO-PROC-004` without copying stderr into the diagnostic. Scripts retain their existing `ProcessResult`.
- For cancellation, call `AutomateProcess.CaptureAsync(fileName, cancellationToken, arguments)`. For host policies, call `AutomateProcess.CaptureAsync(services, spec, cancellationToken)` with a configured host and a `ProcessSpec`. Use the `Automate.NET.Hosting` namespace.
- The short form uses trusted defaults. Any compiled program can call the BCL directly. The `.auto` planner and capability flags cannot restrict arbitrary C#.

### Inspecting nonzero exits

Use the hosting API directly when exit codes carry information. For example,
Git returns 1 for differences between two files.

```csharp
using static Automate.NET.Hosting.AutomateProcess;

var diff = await RunAsync("git", "-c", "core.autocrlf=false", "diff", "--no-index", "--quiet", "--", "old.sql", "new.sql");
Console.WriteLine(diff.ExitCode switch
{
    0 => "Same",
    1 when diff.StdErr.Length == 0 => "Different",
    _ => "Could not compare"
});
```

`RunAsync` returns the existing `ProcessResult` with `ExitCode`, `IsOk`,
`Duration` and both untrimmed text streams (`StdOut` and `StdErr`). It has
the same cancellation and host overloads as `CaptureAsync`. A nonzero
exit completes the observed operation successfully and leaves the decision
to the caller. A launch failure still raises `AUTO-PROC-002`, a process
timeout raises `AUTO-PROC-003` and a host timeout raises `AUTO-RUN-021`.
Cancellation also stops waiting on inherited pipes. See the [limits on
terminating descendants](SHELL-CONFORMANCE.md#current-contract).

### Testing variable arguments

The standalone compiler accepts `--experimental-arguments` for one string variable per argument.

```autocs
var term = "build complete";
var file = "worker 1.events";
hit := $git grep --no-index -h -F -e $term -- $file;
Console.WriteLine(hit);
```

Each variable becomes one element of a C# string array, including empty strings. A quoted `"$term"` remains literal. Null values and embedded NUL characters are rejected before launch. The executable must be literal and a variable must fill the entire argument. Write expressions in C# before the binding. Use the target tool's own option handling, such as Git's `-e` and `--` above, when values may begin with a dash.

## Typed libraries

Ordinary library calls work in either `.cs` or `.autocs`. These helpers are in `Automate.NET.Hosting` and are available transitively from the build package.

```csharp
using static Automate.NET.Hosting.AutomateJson;

var state = await ReadAsync<Checkpoint>("checkpoint.json");
await WriteAsync("checkpoint.json", state with { Offset = state.Offset + 1 });

record Checkpoint(string Source, int Offset);
```

File operations use UTF-8 and standard `System.Text.Json` defaults. Writes stage the complete document in an existing parent directory before replacing the destination. Failed serialization or cancellation before publication leaves the old file intact. Replacement creates a new file, so existing metadata and permissions may change, and a symlink is replaced rather than followed. On Unix the temporary file allows only owner read and write.

Use `GetAsync<T>(client, uri, cancellationToken)` for a typed GET with web JSON defaults and a caller-owned `HttpClient`. Both reads reject JSON null with `JsonException`. Missing files, HTTP errors and cancellation retain their .NET exception types. All three methods accept an optional final cancellation token.

### Reading local Git history

The optional `Automate.NET.Git` package works in ordinary C# and compiled `.autocs`. It uses the installed Git executable. It reads a trusted local checkout and requires at least one commit.

```csharp
using Automate.NET.Git;

var repo = await GitRepository.SnapshotAsync(".");
Console.WriteLine($"{repo.Branch ?? "detached"} @ {repo.Head} ({repo.CommitCount} commits)");
```

`GitSnapshot` also provides `Subject`, `FirstDay` and `LastDay`. The two dates are the earliest author date of any locally reachable root and the selected tip's author date, each in its original time zone. Clock skew can reverse them. Shallow checkouts expose only local history. A detached HEAD returns a null branch. Pass a cancellation token as the second argument.

The report pins history reads to one revision and checks that HEAD is consistent when reading the branch. A change during that check raises `InvalidOperationException`. A full snapshot can traverse history twice. For just one field, a dedicated Git command can be cheaper.

### Starting two independent operations

The hosting library accepts two factories returning `Task<T>`. The result types can differ.

```csharp
using static Automate.NET.Hosting.AutomateTasks;

var (text, lines) = await BothAsync(
    () => File.ReadAllTextAsync("title.txt"),
    () => File.ReadAllLinesAsync("items.txt"));
Console.WriteLine($"{text.Trim()} ({lines.Length})");
```

The factories run once, left to right. Their asynchronous work can overlap. Synchronous work inside the first factory delays the second. Both operations finish before the caller sees a result, fault or cancellation, even when a factory throws before returning a task. Each operation controls its own cancellation. Pass a shared token to both when needed.

If both fail, the helper propagates the exception from awaiting the non-generic `Task.WhenAll`, even when the result types match. The returned task exposes one exception. Keep references to the original tasks if both errors are needed.

With the standalone compiler's `--experimental-pair` flag the declaration above can be written on one line as `parallel (text, lines) := (File.ReadAllTextAsync("title.txt"), File.ReadAllLinesAsync("items.txt"));`. Each operation must return a `Task<T>` from a synchronous parameterless lambda. The compiler supplies the two lambdas. The flag is off by default and the build package does not enable it.

### Limiting concurrent work

```csharp
using static Automate.NET.Hosting.AutomateBatch;

var paths = File.ReadAllLines("chapters.txt");
var chapters = await MapAsync(paths, 3, File.ReadAllTextAsync);
Console.WriteLine(string.Join(Environment.NewLine, chapters));
```

`MapAsync` takes a finite sequence, a positive concurrency limit, a function returning `Task<TResult>` and an optional cancellation token. It reads the sequence once and returns an array in input order. The limit controls concurrent operations. All results are stored in memory, so consider `Parallel.ForEachAsync` for reductions that can discard each item immediately.

The callback receives a worker token. Pass it to cancellable APIs. A failure or caller cancellation signals the workers and the helper waits for started work to finish. Callbacks that ignore cancellation can delay completion. Awaiting the result propagates one failure. Caller cancellation during cleanup can take precedence over a prior worker failure. When the input already consists of a few fixed tasks within the limit, `Task.WhenAll` may be simpler.

### Measuring an await shorthand

The comparison suite passes `--experimental-await` to the standalone compiler for new scenarios. With this flag, `state := ReadAsync<Checkpoint>("checkpoint.json");` declares a local equivalent to `var state = await (ReadAsync<Checkpoint>("checkpoint.json"));`. One complete, awaitable C# expression must fit on the line. An initial `$` still selects the process syntax. Roslyn checks the actual types. The feature stays outside the default grammar because savings in the first experiment fell below the [roadmap threshold](../ROADMAP.md).

## Build and diagnostics

MSBuild writes the project source list under the intermediate output path and launches the translator once for all `.autocs` files in that target framework. The generated files in `autocs/` retain each source's relative directory. The translator checks their contents on every build and only rewrites missing or changed files. MSBuild also tracks source removal, conditional compilation symbols and nullable mode. Run a normal build after changing any of these inputs.

A `#line` directive maps compiler errors to the original file and line. Column positions on an expanded line can differ. The translator reports malformed bindings as `AUTOCS001` and I/O errors as `AUTOCS002`. It never executes a command while translating a binding.

The compiler can also be inspected separately with `dotnet Automate.NET.Compiler.dll input.autocs output.g.cs`. The standard CLI, formatter and language server still target `.auto`. The [compatibility check](../benchmarks/README.md#checking-c-compatibility) verifies preservation of tracked C# sources in two symbol configurations. It covers this repository's examples and code, without claiming complete C# compatibility.
