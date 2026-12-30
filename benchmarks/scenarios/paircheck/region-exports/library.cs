using static Automate.NET.Hosting.AutomateTasks;

var (region, count) = await BothAsync(() => File.ReadAllTextAsync("region (east, west).txt"), () => Task.Run(() => Directory.EnumerateFiles("exports", "*.csv").Count()));
Console.WriteLine($"{region.Trim()}: {count} exports");
