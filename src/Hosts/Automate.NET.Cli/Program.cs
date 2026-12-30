using Automate.NET.Binding;
using Automate.NET.Core;
using Automate.NET.Hosting;
using Automate.NET.Runtime;
using Automate.NET.Syntax;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

var original = args.ToList();
var arguments = new List<string>();
var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
bool denyByDefault = false;

for (int i = 0; i < original.Count; i++)
{
    if (original[i].Equals("--deny-by-default", StringComparison.OrdinalIgnoreCase))
    {
        denyByDefault = true;
        continue;
    }

    if (original[i].Equals("--allow", StringComparison.OrdinalIgnoreCase))
    {
        if (i + 1 >= original.Count)
        {
            Console.Error.WriteLine("--allow requires a capability name.");
            return 2;
        }
        allowed.Add(original[++i]);
        continue;
    }

    arguments.Add(original[i]);
}

if (arguments.Count == 0) return Usage();
string command = arguments[0].ToLowerInvariant();
if (command is "--help" or "-h" or "help")
    return Usage(help: true);
string[] rest = arguments.Skip(1).ToArray();
AutomateProject? project;
try
{
    project = TryLoadProject(command, rest);
}
catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"automate: {exception.Message}");
    return 2;
}
if (project is not null) foreach (string capability in project.Manifest.Capabilities) allowed.Add(capability);

var options = new AutomateOptions
{
    AllowedCapabilities = denyByDefault || allowed.Count > 0 ? allowed : null
};
if (project?.Manifest.Execution is { } execution)
{
    options.ConfigureExecution = policy =>
    {
        if (execution.Timeout is { } timeout)
            policy.DefaultTimeout = timeout;
        if (execution.Parallelism is { } parallelism)
            policy.MaxParallelism = parallelism;
    };
}

using ServiceProvider host = AutomateHost.Create(options);
AutomateEngine engine = host.GetRequiredService<AutomateEngine>();
LanguageSnapshot language = host.GetRequiredService<LanguageSnapshot>();
LanguageIntrospectionService introspection = host.GetRequiredService<LanguageIntrospectionService>();
var json = new JsonSerializerOptions { WriteIndented = true };

switch (command)
{
    case "run":
        {
            SourceComposition sources = await ReadSources(rest, project);
            RuntimeResult result = await engine.RunAsync(sources.Text);
            if (!result.Success)
            {
                // Re-check on failure so static diagnostics keep their candidate details; the check is deterministic,
                // so it fails exactly when the run stopped before execution.
                CheckResult check = engine.Check(sources.Text);
                WriteErrors(check.Success
                    ? result.Diagnostics.SelectMany(diagnostic => AutomateDiagnosticFormatter.Format(sources, diagnostic))
                    : AutomateDiagnosticFormatter.Format(sources, check));
                return 1;
            }
            BoundScript? bound = sources.Origin == SourceOrigin.Inline && result.Result is not null ? engine.Check(sources.Text).Bound : null;
            if (AutomateRunOutput.ShouldEchoResult(sources.Origin, result.Result, bound))
                Console.WriteLine(Format(result.Result!));
            return 0;
        }
    case "check":
        {
            SourceComposition sources = await ReadSources(rest, project);
            CheckResult result = engine.Check(sources.Text);
            WriteErrors(AutomateDiagnosticFormatter.Format(sources, result));
            Console.WriteLine(result.Success ? "OK" : "FAILED");
            return result.Success ? 0 : 1;
        }
    case "format":
        return FormatSources(engine, await ReadSources(rest, project), project);
    case "plan":
        Console.WriteLine(JsonSerializer.Serialize(engine.Plan((await ReadSources(rest, project)).Text), json));
        return 0;
    case "explain":
        Console.WriteLine(engine.Explain((await ReadSources(rest, project)).Text));
        return 0;
    case "verbs":
        foreach (VerbDescriptor verb in language.Verbs)
            Console.WriteLine($"{verb.Name}\t{verb.StableId}\toverloads={verb.Implementations.Count}\taliases=[{string.Join(',', verb.Aliases)}]");
        return 0;
    case "verb":
        if (rest.Length == 0)
            return Usage();
        Console.WriteLine(introspection.DescribeVerb(rest[0]));
        return 0;
    case "qualifiers":
        foreach (QualifierDescriptor qualifier in language.Qualifiers)
            Console.WriteLine($"{qualifier.Name}\t{qualifier.TargetType?.Name ?? "?"}\t{qualifier.StableId}\taliases=[{string.Join(',', qualifier.AllAliases)}]");
        return 0;
    case "modules":
        foreach (ModuleDescriptor module in language.Modules)
            Console.WriteLine($"{module.Name}\t{module.Version}\t{module.StableId}\tdeps=[{string.Join(',', module.Dependencies)}]\tassemblies=[{string.Join(',', module.Assemblies)}]");
        return 0;
    case "language":
        Console.WriteLine(introspection.ToJson());
        return 0;
    default:
        return Usage();
}

static async Task<SourceComposition> ReadSources(string[] values, AutomateProject? project)
{
    if (project is not null)
        return SourceComposition.FromProject(project, Directory.GetCurrentDirectory());
    if (values.Length == 0)
        return SourceComposition.FromText(await Console.In.ReadToEndAsync());
    if (values.Length == 1 && File.Exists(values[0]))
        return SourceComposition.FromFile(values[0]);
    return SourceComposition.FromText(string.Join(' ', values));
}

// Formats each document on its own; a multi-file project gets a "# file:" header per document, which keeps the
// combined output a valid program because headers are comments.
static int FormatSources(AutomateEngine engine, SourceComposition sources, AutomateProject? project)
{
    bool headers = project is not null && sources.Segments.Count > 1;
    int exitCode = 0;
    for (int i = 0; i < sources.Segments.Count; i++)
    {
        SourceDocument document = sources.Segments[i].Document;
        ParseResult parse = engine.Parse(document.Text);
        if (!parse.Success)
        {
            SourceComposition single = SourceComposition.Create(sources.Origin, [document]);
            WriteErrors(parse.Diagnostics.SelectMany(diagnostic => AutomateDiagnosticFormatter.Format(single, diagnostic)));
            exitCode = 1;
            continue;
        }
        if (headers)
        {
            if (i > 0)
                Console.WriteLine();
            Console.WriteLine($"# file: {Path.GetRelativePath(project!.RootDirectory, document.FilePath!).Replace('\\', '/')}");
        }
        // Passing the source keeps blank lines and the verbatim text of string literals.
        Console.WriteLine(engine.Format(parse.Script, document.Text));
    }
    return exitCode;
}

static void WriteErrors(IEnumerable<string> lines)
{
    foreach (string line in lines)
        Console.Error.WriteLine(line);
}

static AutomateProject? TryLoadProject(string command, string[] values)
{
    if (command is not ("run" or "check" or "format" or "plan" or "explain"))
        return null;
    string? candidate = values.Length == 1 && (Directory.Exists(values[0]) || Path.GetFileName(values[0]).Equals(AutomateProjectLoader.ManifestFileName, StringComparison.OrdinalIgnoreCase))
        ? values[0]
        : values.Length == 0 && File.Exists(Path.Combine(Directory.GetCurrentDirectory(), AutomateProjectLoader.ManifestFileName))
            ? Directory.GetCurrentDirectory()
            : null;
    return candidate is null ? null : AutomateProjectLoader.Load(candidate);
}

static string Format(object value) => value is string text ? text : JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true });

static int Usage(bool help = false)
{
    TextWriter output = help ? Console.Out : Console.Error;
    output.WriteLine("Automate.NET");
    output.WriteLine("  automate run|check|format|plan|explain [file.auto|project|script] [--deny-by-default] [--allow capability]");
    output.WriteLine("  automate verbs | verb GET | qualifiers | modules | language");
    output.WriteLine("  automate --help");
    return help ? 0 : 2;
}
