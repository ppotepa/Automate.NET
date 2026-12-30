using System.Text.Json;

using var config = JsonDocument.Parse(await File.ReadAllTextAsync("samples/repo-pulse/pulse.config.json"));
var properties = config.RootElement.EnumerateObject();
foreach (var group in properties.GroupBy(p => p.Value.ValueKind))
    Console.WriteLine($"{group.Key} {group.Count()}");
