var dotnet = await Dotnet("--version");
var git = await Git("--version");
Console.WriteLine($".NET {dotnet}, {git}");
