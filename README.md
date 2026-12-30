# Automate.NET

**Write typed automation scripts for .NET. Check the code and inspect its execution plan before you run it.**

Automate.NET uses short English sentences to work with files, JSON, HTTP, processes and collections. Each operation binds to a typed .NET implementation. You can write scripts in `.auto` files, embed the engine in a .NET application, or extend the language with C# modules.

```auto
LIST FILES IN {demo} WITH "*.auto",
THEN COUNT INTO [count].

SAY "Found [count] scripts.".
```

This script prints `Found 5 scripts.` in the current checkout. The comma and `THEN` pass the list of files to `COUNT`. `INTO` names the result, and a period ends the statement.

## Quick start

Install the .NET 8 SDK or a newer SDK with the .NET 8 runtime. From the repository root, install the `Automate.NET.Cli` global tool from source.

**Windows PowerShell**

```powershell
.\install.ps1
```

**macOS and Linux**

```sh
bash ./install.sh
```

Run the [demo project](demo/README.md) from the repository root.

```sh
automate check demo
automate plan demo
automate run demo
```

- **check** validates syntax, types and overloads without executing the script.
- **plan** shows the selected operations, bindings and required capabilities as JSON. When consuming the plan programmatically, check its `Success` field.
- **run** executes the program. The demo reads a local file, processes JSON, and recovers from a missing optional file.

Use `automate --help` for the command list. To explore the installed vocabulary, try `automate verbs`, `automate verb GET` and `automate modules`.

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

An [`automate.json` manifest](demo/automate.json) selects the entry script, shared sources and execution settings. Source files run in manifest order, followed by the entry file. Relative paths in scripts resolve against the working directory.

| Example | What it demonstrates |
| --- | --- |
| [Text pipeline](demo/pipeline.auto) | Read, trim and uppercase lines |
| [Records](demo/records.auto) | Define and use an immutable typed record |
| [Native processes](demo/native-process.auto) | Capture output and check process results |
| [Showcase](demo/showcase.auto) | Combine functions, JSON, parallel loops and failure handling |
| [Repository dashboard](samples/repo-pulse/README.md) | Build HTML, Markdown and JSON reports across multiple source files |

## Migrating from FluNET.Classic

This is a breaking rename on `main`. The current development package version is `0.2.0-alpha.2`.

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
