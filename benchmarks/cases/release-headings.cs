foreach (var line in File.ReadLines("CHANGELOG.md").Where(line => line.StartsWith("## [")))
    Console.WriteLine(line[4..line.IndexOf(']')]);
