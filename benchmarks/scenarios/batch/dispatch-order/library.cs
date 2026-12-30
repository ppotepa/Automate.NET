using static Automate.NET.Hosting.AutomateBatch;

var files = await File.ReadAllLinesAsync("dispatch.txt");
var notices = await MapAsync(files, 3, File.ReadAllTextAsync);
foreach (var notice in notices)
    Console.WriteLine(notice.Trim());
