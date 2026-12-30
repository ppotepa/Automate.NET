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
- Bare arguments are literal text. Shell expansion, pipelines, redirection, interpolation, inline expressions, multiline commands and implicit parallelism are unavailable. Use the C# API for dynamic values.
- The result is a string with leading and trailing whitespace removed. A missing executable raises `AUTO-PROC-002`. A nonzero exit raises `AUTO-PROC-004` without copying stderr into the diagnostic. Scripts retain their existing `ProcessResult`.
- For cancellation, call `AutomateProcess.CaptureAsync(fileName, cancellationToken, arguments)`. For host policies, call `AutomateProcess.CaptureAsync(services, spec, cancellationToken)` with a configured host and a `ProcessSpec`. Use the `Automate.NET.Hosting` namespace.
- The short form uses trusted defaults. Any compiled program can call the BCL directly. The `.auto` planner and capability flags cannot restrict arbitrary C#.

## Build and diagnostics

MSBuild translates active bindings under the intermediate output path in `autocs/`. A `#line` directive maps compiler errors to the original file and line. Column positions on an expanded line can differ. The translator reports malformed bindings as `AUTOCS001` and I/O errors as `AUTOCS002`. It never executes a command while translating a binding.

The compiler can also be inspected separately with `dotnet Automate.NET.Compiler.dll input.autocs output.g.cs`. The standard CLI, formatter and language server still target `.auto`. The preview does not claim complete C# compatibility. The [benchmarks](../benchmarks/README.md) test both shortcuts and ordinary C# programs.
