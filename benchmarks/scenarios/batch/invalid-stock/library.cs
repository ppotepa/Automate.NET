using System.Text.Json;
using static Automate.NET.Hosting.AutomateBatch;

string[] paths = ["east.json", "west.json", "north.json"];
try
{
    var units = await MapAsync(paths, 2, ReadUnits);
    Console.WriteLine(string.Join(", ", units));
}
catch (JsonException)
{
    Console.WriteLine("Invalid stock report");
}

static async Task<int> ReadUnits(string path, CancellationToken token)
{
    await using var file = File.OpenRead(path);
    var stock = await JsonSerializer.DeserializeAsync<Stock>(file, cancellationToken: token);
    return stock?.Units ?? throw new JsonException();
}
