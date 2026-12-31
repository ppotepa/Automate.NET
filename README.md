# Automate.NET

**Write typed automation scripts for .NET. Inspect the execution plan before you run them.**

Automate.NET uses short English sentences to work with files, JSON, HTTP, processes and collections. Write a workflow in a `.auto` file and use the CLI to check its types, see which .NET operations it calls and review the capabilities it needs.

Already writing C#? Keep your existing `.cs` files, use the [shared .NET libraries](docs/AUTOCS.md#typed-libraries) or try [process bindings](#experimental-c-extension) in a trusted .NET 8 project. See [how much source they save](#how-much-source-does-the-extension-save).

[Quick start](#quick-start) · [Compare with C#](#read-json-in-automatenet-and-c) · [Examples](#projects-and-examples) · [Embed the engine](#embed-the-engine-in-c) · [Documentation](docs/README.md)

```auto
LIST FILES IN {demo} WITH "*.auto",
THEN COUNT INTO [count].

SAY "Found [count] scripts.".
```

This script prints `Found 5 scripts.` in the current checkout. The comma and `THEN` pass the list of files to `COUNT`. `INTO` names the result, and a period ends the statement.

## Quick start

Install the .NET 8 SDK or a newer SDK with the .NET 8 runtime. To try the language without installing a global tool, clone the repository and run the smallest example.

```sh
git clone https://github.com/ppotepa/Automate.NET.git
cd Automate.NET
dotnet run --project src/Hosts/Automate.NET.Cli -- run demo/hello.auto
```

The script prints `Hello from Automate.NET.`. Run the remaining examples from the repository root so their relative paths resolve correctly.

### Install the CLI

The installer builds the `Automate.NET.Cli` package from your checkout and installs or updates the global `automate` command.

**Windows PowerShell**

```powershell
.\install.ps1
```

**macOS and Linux**

```sh
bash ./install.sh
```

### Check, plan and run

Try the [demo project](demo/README.md).

```sh
automate check demo
automate plan demo
automate run demo
```

- **check** validates syntax, types and overloads without executing the script.
- **plan** shows the selected operations, bindings and required capabilities as JSON. When consuming the plan programmatically, check its `Success` field.
- **run** executes the program. The demo reads a local file, processes JSON, and recovers from a missing optional file.

To see just the plan status and required capabilities in PowerShell, select those fields from the JSON.

```powershell
automate plan demo | ConvertFrom-Json | Select-Object Success, RequiredCapabilities
```

The demo requires `filesystem.read`. A successful check means the program binds correctly. File access and other permissions are enforced when the program runs.

## Read JSON in Automate.NET and C#

Both examples read the title from the [repository dashboard configuration](samples/repo-pulse/pulse.config.json) and print `Automate.NET repository pulse`.

**Automate.NET** · Save this as `title.auto` and run `automate run title.auto`.

```auto
LOAD JSON FROM {samples/repo-pulse/pulse.config.json},
THEN GET TEXT AT "title",
THEN SAY.
```

**C#** · The same task in a .NET console app with implicit usings enabled.

```csharp
using System.Text.Json.Nodes;

var text = await File.ReadAllTextAsync("samples/repo-pulse/pulse.config.json");
var config = JsonNode.Parse(text);
Console.WriteLine(config?["title"]);
```

In the script, the result of `LOAD JSON` supplies the input to `GET TEXT`. The engine uses that input type to select the JSON operation. Run `automate explain title.auto` to see the formatted source and the selected implementations.

## Run a process

Save the following as `status.auto` in a Git repository.

```auto
RUN {git} WITH "status", "--short" INTO [status].
REQUIRE [status] IS OK.

IF [status.StdOut] IS EMPTY, THEN
    SAY "The working tree is clean.".
ELSE
    SAY [status.StdOut].
END IF.
```

```sh
automate check status.auto
automate run status.auto --deny-by-default --allow process.execute
```

The process receives two separate arguments. The script checks its exit code before reading standard output. Review scripts and project manifests before running them. The CLI includes capabilities declared by the project in its allow list. A child process runs with the permissions of the current user.

## Projects and examples

For a single file, pass its path directly to `automate run`. For a project, pass the directory containing [`automate.json`](demo/automate.json). The engine combines the listed sources and entry script into one program.

The [repository dashboard manifest](samples/repo-pulse/automate.json) loads shared reporting tasks before the main script. Its file list looks like this.

```json
{
  "entry": "pulse.auto",
  "sources": ["lib/report.auto"]
}
```

Manifest paths resolve relative to the manifest. Paths used by the running script resolve relative to the working directory. Try `automate check samples/repo-pulse` to validate both files without running tests or contacting external services.

| Example | What it demonstrates |
| --- | --- |
| [Text pipeline](demo/pipeline.auto) | Read, trim and uppercase lines |
| [Records](demo/records.auto) | Define and use an immutable typed record |
| [Native processes](demo/native-process.auto) | Capture output and check process results |
| [Showcase](demo/showcase.auto) | Combine functions, JSON, parallel loops and failure handling |
| [Repository dashboard](samples/repo-pulse/README.md) | Build HTML, Markdown and JSON reports across multiple source files |

## Experimental C# extension

The checkout includes a [C# version of the repository report](samples/repo-pulse-csharp/Program.autocs). From the repository root, run `dotnet run --project samples/repo-pulse-csharp` with Git on your path.

```autocs
branch := $git rev-parse --abbrev-ref HEAD;
head := $git log -1 --format=%h;
Console.WriteLine($"{branch} {head}");
```

Each binding declares a local string, awaits the process and trims its standard output. A nonzero exit throws. Ordinary C# handles the rest. The build translates `.autocs` files to C# before compilation. It leaves `.cs` files untouched.

The same program in ordinary C# uses the hosting library directly.

```csharp
using static Automate.NET.Hosting.AutomateProcess;

var branch = await CaptureAsync("git", "rev-parse", "--abbrev-ref", "HEAD");
var head = await CaptureAsync("git", "log", "-1", "--format=%h");
Console.WriteLine($"{branch} {head}");
```

When an exit code has meaning, use [`RunAsync`](docs/AUTOCS.md#inspecting-nonzero-exits). It returns the exit code, elapsed time and both untrimmed text streams, even on a nonzero exit.

Only run trusted projects. Compiled C# has the application's permissions. The `.auto` planner and CLI capability flags do not restrict it. See [syntax, packaging and limitations](docs/AUTOCS.md).

### How much source does the extension save?

The [fixed 100-task comparison](benchmarks/README.md#comparing-revisions) checks program output before counting tokens. On `o200k_base`, C# with reusable helpers saved a median **12.04%** over standalone C#. The additional savings from syntax depended on the workload.

| Comparison with C# using the same helpers | Median savings per task | Shorter / equal / longer |
|---|---:|---:|
| Default project, using ordinary C# where a feature is unavailable | 0.00% | 11 / 85 / 4 |
| Standalone compiler with the experimental options | 2.94% | 69 / 23 / 8 |

These counts exclude setup. A [separate project with nine process tasks](benchmarks/README.md#measuring-a-complete-project) counts the project file and shared code once. The choice of C# baseline matters.

| Nine tasks in one project | C# with Hosting | Default `.autocs` | Savings |
|---|---:|---:|---:|
| Original examples with two C# wrappers | 703 | 624 | 11.24% |
| [Inline C#](benchmarks/projects/inline.cs) and [a mix of C# and bindings](benchmarks/projects/mixed.autocs) | 624 | 601 | 3.69% |

Using `await` directly in C# expressions matched the original extension's token count. The mixed program kept inline C# and used bindings where they helped. These are source tokens for one project. They exclude instructions, tools and repairs during an agent session.

The full suite also includes [four tasks that inspect exit codes](benchmarks/README.md#commands-with-nonzero-exits). Across all 104 tasks the helper library saved a median 13.87% over standalone C#. The default grammar saved an additional 0.00% at the median and the experimental options saved 2.67% over the helper baseline.

A separate [three-author exercise](benchmarks/briefs/rotation/README.md) used the default package. Only one of the three tasks used new syntax. The other two illustrate how formatting and validation choices can change token counts even in ordinary C#.

## Embed the engine in C#

Reference [`Automate.NET.Hosting`](src/Hosts/Automate.NET.Hosting/Automate.NET.Hosting.csproj) from a .NET 8 console project with implicit usings enabled. The following program runs the same `title.auto` script with a host that grants only file reads.

```csharp
using Automate.NET.Hosting;
using Automate.NET.Runtime;
using Microsoft.Extensions.DependencyInjection;

using var host = AutomateHost.Create(new AutomateOptions
{
    AllowedCapabilities = new HashSet<string> { "filesystem.read" }
});
var engine = host.GetRequiredService<AutomateEngine>();
var source = await File.ReadAllTextAsync("title.auto");
var result = await engine.RunAsync(source);
foreach (var diagnostic in result.Diagnostics)
    Console.Error.WriteLine($"{diagnostic.Code}: {diagnostic.Message}");
return result.Success ? 0 : 1;
```

Use `engine.Check(source)` for diagnostics or `engine.Plan(source)` to inspect operations without executing them. To add your own verbs, see the [C# module SDK](docs/SDK.md).

## CLI reference

| Command | Result |
| --- | --- |
| `automate format demo/pipeline.auto` | Print canonical source to stdout |
| `automate explain demo/pipeline.auto` | Show canonical source and its execution plan |
| `automate verbs` / `automate verb GET` | List verbs or inspect overloads of one verb |
| `automate modules` / `automate qualifiers` | Explore the vocabulary loaded by the host |
| `automate language` | Export the language description as JSON |

Run `automate --help` for usage or read the [CLI guide](docs/CLI.md) for inputs, exit codes and diagnostics.

## Migrating from FluNET.Classic

This is a breaking rename on `main`. The current development package version is `0.2.0-alpha.2`.

<details>
<summary>Upgrade an existing project or host</summary>

| Previous name | Automate.NET |
| --- | --- |
| `fluc` / `FluNET.Classic.Cli` | `automate` / `Automate.NET.Cli` |
| `*.flu` / `flu.json` | `*.auto` / `automate.json` |
| `FluNET.sln` / `FluNET.Classic.*` | `Automate.NET.sln` / `Automate.NET.*` |
| `FluNetHost` / `ClassicEngine` | `AutomateHost` / `AutomateEngine` |
| `AddFluNetClassic` / `FluNetOptions` | `AddAutomate` / `AutomateOptions` |
| `FluRecord` / `FluRecordSchema` | `AutomateRecord` / `AutomateRecordSchema` |
| `flunet.classic` / `flunet.module` | `automate.net` / `automate.module` |
| `flunet-language-server` / `flunet` | `automate-language-server` / `automate` |
| `FLU-` diagnostic prefix | `AUTO-` |

Update `entry`, `sources`, script paths, editor settings and CI commands. Rebuild custom modules and regenerate their manifests because default implementation IDs depend on CLR type names. The installer leaves the previous CLI installed.

</details>

## Develop and extend

```sh
dotnet build Automate.NET.sln -c Release
dotnet test Automate.NET.sln -c Release
```

The [engine](src/Engine) parses and binds scripts to a shared language model. [Modules](src/Modules) supply the vocabulary. [Tooling](src/Tooling) reuses the compiler for editor services and SDK validation. [Hosts](src/Hosts) compose the CLI, language server and embeddable runtime.

- [Language guide](docs/LANGUAGE.md) and [executable language examples](docs/examples/language-surface.auto)
- [CLI and project files](docs/CLI.md) and [native process behavior](docs/SHELL-CONFORMANCE.md)
- [Architecture](docs/ARCHITECTURE.md), [module SDK](docs/SDK.md) and [editor tooling](docs/TOOLING.md)
- [Roadmap](ROADMAP.md), [changelog](CHANGELOG.md) and [release notes](docs/RELEASE-NOTES-0.2.md)

Released under the [MIT license](LICENSE).
