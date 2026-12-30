using System.Text.Json.Nodes;

var config = JsonNode.Parse(await File.ReadAllTextAsync("samples/repo-pulse/pulse.config.json"));
Console.WriteLine(config?["title"]);
