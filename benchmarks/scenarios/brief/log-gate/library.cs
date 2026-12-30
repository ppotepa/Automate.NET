using static Automate.NET.Hosting.AutomateBatch;

var paths = await File.ReadAllLinesAsync("plan.txt");
var counts = await MapAsync(paths, 3, async (path, ct) =>
    (await File.ReadAllLinesAsync(path, ct)).Count(line => line.StartsWith("ERROR ", StringComparison.Ordinal)));

foreach (var (path, count) in paths.Zip(counts))
    Console.WriteLine($"{path} = {count}");
Console.WriteLine(counts.Any(n => n > 0) ? "BLOCK" : "PASS");
