var paths = await File.ReadAllLinesAsync("plan.txt");
var counts = new int[paths.Length];
await Parallel.ForAsync(0, paths.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 },
    async (i, ct) =>
    {
        var lines = await File.ReadAllLinesAsync(paths[i], ct);
        counts[i] = lines.Count(line => line.StartsWith("ERROR ", StringComparison.Ordinal));
    });

foreach (var (path, count) in paths.Zip(counts))
    Console.WriteLine($"{path} = {count}");
Console.WriteLine(counts.Any(n => n > 0) ? "BLOCK" : "PASS");
