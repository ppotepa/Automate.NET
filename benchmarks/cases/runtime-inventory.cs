var sdks = await Dotnet("--list-sdks");
var runtimes = await Dotnet("--list-runtimes");
Console.WriteLine($"SDKs: {sdks.Split('\n').Length}");
Console.WriteLine(string.Join('\n', runtimes.Split('\n').Where(x => x.StartsWith("Microsoft.NETCore.App "))));
