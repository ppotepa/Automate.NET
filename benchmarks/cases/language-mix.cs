var paths = await Git("ls-files -- src");
var groups = paths.Split('\n').GroupBy(path => Path.GetExtension(path.TrimEnd()));
foreach (var group in groups.OrderByDescending(g => g.Count()))
    Console.WriteLine($"{group.Key} {group.Count()}");
