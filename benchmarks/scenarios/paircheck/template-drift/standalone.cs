var templates = await Task.WhenAll(File.ReadAllTextAsync("published.txt"), File.ReadAllTextAsync("staging.txt"));
Console.WriteLine(templates[0] == templates[1] ? "in sync" : "changed");
