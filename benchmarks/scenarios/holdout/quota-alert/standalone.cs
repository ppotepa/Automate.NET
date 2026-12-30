using System.Text.Json;

using var input = File.OpenRead("usage.json");
var usage = await JsonSerializer.DeserializeAsync<Dictionary<string, int>>(input);
foreach (var (team, used) in usage!)
    if (used >= 90)
        Console.WriteLine($"{team} {used}%");
