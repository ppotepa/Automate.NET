var region = File.ReadAllTextAsync("region (east, west).txt");
var count = Task.Run(() => Directory.EnumerateFiles("exports", "*.csv").Count());
await Task.WhenAll(region, count);
Console.WriteLine($"{region.Result.Trim()}: {count.Result} exports");
