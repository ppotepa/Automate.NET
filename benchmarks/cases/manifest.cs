using System.Text.Json;

using var project = JsonDocument.Parse(await File.ReadAllTextAsync("samples/repo-pulse/automate.json"));
var sources = project.RootElement.GetProperty("sources");
foreach (var source in sources.EnumerateArray())
    Console.WriteLine(Path.Combine("samples/repo-pulse", source.GetString()!));
