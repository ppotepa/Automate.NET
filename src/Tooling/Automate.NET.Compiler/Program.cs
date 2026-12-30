using Automate.NET.Compiler;

bool experimentalAwait = false, experimentalPair = false, experimentalArguments = false;
while (args.Length >= 3 && args[^1] is "--experimental-await" or "--experimental-pair" or "--experimental-arguments")
{
    experimentalAwait |= args[^1] == "--experimental-await";
    experimentalPair |= args[^1] == "--experimental-pair";
    experimentalArguments |= args[^1] == "--experimental-arguments";
    args = args[..^1];
}
if (args.Length is < 2 or > 4)
{
    Console.Error.WriteLine("Usage: Automate.NET.Compiler <input.autocs> <output.g.cs> [defines] [nullable] [--experimental-await] [--experimental-pair] [--experimental-arguments]");
    return 2;
}

string input = Path.GetFullPath(args[0]);
string output = Path.GetFullPath(args[1]);
if (!input.EndsWith(".autocs", StringComparison.OrdinalIgnoreCase) ||
    !output.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
    input.Contains('"') || input.Contains('\r') || input.Contains('\n'))
{
    Console.Error.WriteLine("Expected a .autocs source and a .cs output path.");
    return 2;
}

try
{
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
    string translated = ProcessBindings.Translate(File.ReadAllText(input), defines, experimentalAwait, experimentalPair, experimentalArguments);
    string generated = $"{nullable}#line 1 \"{input}\"\n{translated}";
    if (!File.Exists(output) || File.ReadAllText(output) != generated)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllText(output, generated);
    }
    return 0;
}
catch (BindingSyntaxException error)
{
    Console.Error.WriteLine($"{input}({error.Line},{error.Column}): error AUTOCS001: {error.Message}");
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"{input}: error AUTOCS002: {error.Message}");
}
return 1;
