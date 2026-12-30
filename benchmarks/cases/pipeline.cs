foreach (var line in await File.ReadAllLinesAsync("demo/data/mission.txt"))
    Console.WriteLine(line.Trim().ToUpperInvariant());
