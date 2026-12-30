using static Automate.NET.Hosting.AutomateJson;

var state = await ReadAsync<Checkpoint>("checkpoint.json");
var next = state with { Offset = state.Offset + 1 };
await WriteAsync("checkpoint.json", next);
Console.WriteLine(await File.ReadAllTextAsync("checkpoint.json"));
