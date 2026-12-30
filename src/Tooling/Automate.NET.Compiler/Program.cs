using Automate.NET.Compiler;

BindingExperiments experiments = BindingExperiments.None;
bool batch = args.FirstOrDefault() == "--batch";
if (batch)
    args = args[1..];
while (!batch && args.Length >= 3 && args[^1].StartsWith("--", StringComparison.Ordinal))
{
    var option = args[^1] switch
    {
        "--experimental-await" => BindingExperiments.Await,
        "--experimental-pair" => BindingExperiments.Pair,
        "--experimental-arguments" => BindingExperiments.Arguments,
        _ => BindingExperiments.None
    };
    if (option == BindingExperiments.None)
        break;
    experiments |= option;
    args = args[..^1];
}
if (args.Length is < 2 or > 4 || args.Skip(2).Any(arg => arg.StartsWith("--", StringComparison.Ordinal)))
{
    Console.Error.WriteLine("Usage: Automate.NET.Compiler <input.autocs> <output.g.cs> [defines] [nullable] [--experimental-await] [--experimental-pair] [--experimental-arguments]");
    Console.Error.WriteLine("       Automate.NET.Compiler --batch <sources.list> <output-directory> [defines] [nullable]");
    return 2;
}

string[] defines = args.Length > 2
    ? args[2].Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    : [];
string nullable = args.ElementAtOrDefault(3)?.ToLowerInvariant() switch
{
    "enable" => "#nullable enable\n",
    "annotations" => "#nullable enable annotations\n",
    "warnings" => "#nullable enable warnings\n",
    _ => ""
};

string input = args[0];
try
{
    string destination = Path.GetFullPath(args[1]);
    string[] files = batch ? File.ReadAllLines(args[0]) : [args[0]];
    foreach (string file in files)
    {
        input = Path.GetFullPath(file);
        string output = destination;
        if (batch)
        {
            // MSBuild writes the list and runs this process in the project directory.
            string relative = Path.GetRelativePath(Environment.CurrentDirectory, input);
            if (Path.IsPathRooted(relative) || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                Console.Error.WriteLine($"{input}: error AUTOCS002: Batch inputs must be inside the project directory.");
                return 1;
            }
            output = Path.Combine(destination, relative + ".g.cs");
        }

        if (!input.EndsWith(".autocs", StringComparison.OrdinalIgnoreCase) ||
            !output.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
            input.IndexOfAny(['"', '\r', '\n']) >= 0)
        {
            Console.Error.WriteLine("Expected a .autocs source and a .cs output path.");
            return 2;
        }

        string translated = ProcessBindings.Translate(File.ReadAllText(input), defines, experiments);
        string generated = $"{nullable}#line 1 \"{input}\"\n{translated}";
        if (!File.Exists(output) || File.ReadAllText(output) != generated)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            File.WriteAllText(output, generated);
        }
    }
    return 0;
}
catch (BindingSyntaxException error)
{
    Console.Error.WriteLine($"{input}({error.Line},{error.Column}): error AUTOCS001: {error.Message}");
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
{
    Console.Error.WriteLine($"{input}: error AUTOCS002: {error.Message}");
}
return 1;
