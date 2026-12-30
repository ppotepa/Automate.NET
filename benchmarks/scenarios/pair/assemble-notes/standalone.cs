Console.Write(string.Concat(await Task.WhenAll(File.ReadAllTextAsync("intro.txt"), File.ReadAllTextAsync("notes.txt"))));
