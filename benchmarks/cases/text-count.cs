var lines = await File.ReadAllLinesAsync("demo/data/mission.txt");
var words = lines.SelectMany(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries));
Console.WriteLine(words.Distinct(StringComparer.OrdinalIgnoreCase).Count());
