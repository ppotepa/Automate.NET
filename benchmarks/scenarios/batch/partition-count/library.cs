using static Automate.NET.Hosting.AutomateBatch;

var partitions = Directory.EnumerateFiles(".", "*.orders");
var counts = await MapAsync(partitions, 3, async (file, ct) => (await File.ReadAllLinesAsync(file, ct)).Length);
Console.WriteLine(counts.Sum());
