using static Automate.NET.Hosting.AutomateBatch;

string[] regions = ["north", "south", "west", "east"];
var units = await MapAsync(regions, 2, async (region, ct) => (await File.ReadAllLinesAsync($"{region}.txt", ct)).Sum(int.Parse));
foreach (var (region, count) in regions.Zip(units))
    Console.WriteLine($"{region}: {count}");
