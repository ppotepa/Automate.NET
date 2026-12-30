using static Automate.NET.Hosting.AutomateBatch;

string[] lists = ["launch.lst", "training.lst"];
var groups = await MapAsync(lists, 2, (file, ct) => File.ReadAllLinesAsync(file, ct));
var chapters = groups.SelectMany(group => group).Distinct().ToArray();
var titles = await MapAsync(chapters, 2, async (file, ct) => (await File.ReadAllLinesAsync(file, ct))[0]);
Console.WriteLine(string.Join(" / ", titles));
