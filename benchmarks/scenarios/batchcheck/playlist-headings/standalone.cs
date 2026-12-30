string[] lists = ["launch.lst", "training.lst"];
var options = new ParallelOptions { MaxDegreeOfParallelism = 2 };
var groups = new string[lists.Length][];
await Parallel.ForAsync(0, lists.Length, options,
    async (i, ct) => groups[i] = await File.ReadAllLinesAsync(lists[i], ct));
var chapters = groups.SelectMany(group => group).Distinct().ToArray();
var titles = new string[chapters.Length];
await Parallel.ForAsync(0, chapters.Length, options,
    async (i, ct) => titles[i] = (await File.ReadAllLinesAsync(chapters[i], ct))[0]);
Console.WriteLine(string.Join(" / ", titles));
