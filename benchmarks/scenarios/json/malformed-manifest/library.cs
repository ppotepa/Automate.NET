using System.Text.Json;
using static Automate.NET.Hosting.AutomateJson;

try
{
    var manifest = await ReadAsync<Manifest>("manifest.json");
    Console.WriteLine(manifest.Version);
}
catch (JsonException)
{
    Console.WriteLine("Invalid manifest");
}
