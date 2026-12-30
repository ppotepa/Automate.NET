var pages = await Task.WhenAll(File.ReadAllLinesAsync("east.txt"), File.ReadAllLinesAsync("west.txt"));
Console.WriteLine(pages.SelectMany(page => page).Distinct().Count());
