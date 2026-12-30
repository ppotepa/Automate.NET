var groups = await Task.WhenAll(File.ReadAllLinesAsync("launch.lst"), File.ReadAllLinesAsync("training.lst"));
var chapters = groups.SelectMany(group => group).Distinct().ToArray();
var titles = new string[chapters.Length];
await Parallel.ForAsync(0, chapters.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 },
    async (i, ct) => titles[i] = (await File.ReadAllLinesAsync(chapters[i], ct))[0]);
Console.WriteLine(string.Join(" / ", titles));
