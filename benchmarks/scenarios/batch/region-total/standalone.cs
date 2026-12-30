string[] regions = ["north", "south", "west", "east"];
var units = new int[regions.Length];
await Parallel.ForAsync(0, regions.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 },
    async (i, ct) => units[i] = (await File.ReadAllLinesAsync($"{regions[i]}.txt", ct)).Sum(int.Parse));
foreach (var (region, count) in regions.Zip(units))
    Console.WriteLine($"{region}: {count}");
