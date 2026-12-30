using static Automate.NET.Hosting.AutomateBatch;

var groups = await MapAsync(["launch.lst", "training.lst"], 2, File.ReadAllLinesAsync);
var chapters = groups.SelectMany(group => group).Distinct().ToArray();
var titles = await MapAsync(chapters, 2, async (file, ct) => (await File.ReadAllLinesAsync(file, ct))[0]);
Console.WriteLine(string.Join(" / ", titles));
