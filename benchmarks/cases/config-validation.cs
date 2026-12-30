using System.Text.Json.Nodes;

var config = JsonNode.Parse(await File.ReadAllTextAsync("samples/repo-pulse/pulse.config.json"))!;
if (config["largeFileBytes"]!.GetValue<int>() <= 0)
    throw new InvalidDataException("largeFileBytes must be positive");
Console.WriteLine(config["targetChannel"]);
