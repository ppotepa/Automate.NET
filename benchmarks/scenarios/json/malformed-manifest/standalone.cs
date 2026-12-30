using System.Text.Json;

try
{
    var manifest = JsonSerializer.Deserialize<Manifest>(await File.ReadAllTextAsync("manifest.json"));
    Console.WriteLine(manifest.Version);
}
catch (JsonException)
{
    Console.WriteLine("Invalid manifest");
}
