using System.Text.Json;

var lists = await Task.WhenAll(File.ReadAllLinesAsync("approved.txt"), File.ReadAllLinesAsync("installed.txt"));
var install = lists[0].Except(lists[1]).Order(StringComparer.Ordinal).ToArray();
var remove = lists[1].Except(lists[0]).Order(StringComparer.Ordinal).ToArray();
await File.WriteAllTextAsync("plan.json", JsonSerializer.Serialize(new { install, remove }));
Console.WriteLine($"Install {install.Length}, remove {remove.Length}");
