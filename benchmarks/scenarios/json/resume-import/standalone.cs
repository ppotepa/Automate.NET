using System.Text.Json;

var state = JsonSerializer.Deserialize<Checkpoint>(await File.ReadAllTextAsync("checkpoint.json"));
var next = state with { Offset = state.Offset + 1 };
await File.WriteAllTextAsync("checkpoint.json", JsonSerializer.Serialize(next));
Console.WriteLine(await File.ReadAllTextAsync("checkpoint.json"));
