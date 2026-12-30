using static Automate.NET.Hosting.AutomateBatch;

var pages = await MapAsync(["east.txt", "west.txt"], 2, File.ReadAllLinesAsync);
Console.WriteLine(pages.SelectMany(page => page).Distinct().Count());
