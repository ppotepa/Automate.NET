using System.Text.Json;

string[] paths = ["east.json", "west.json", "north.json"];
try
{
    var units = new int[paths.Length];
    await Parallel.ForAsync(0, paths.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 },
        async (i, ct) => units[i] = await ReadUnits(paths[i], ct));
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
