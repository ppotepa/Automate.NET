using static Automate.NET.Hosting.AutomateBatch;

var files = File.ReadAllLines("invoices.txt");
var totals = await MapAsync(files, 3, async (path, ct) => (await File.ReadAllLinesAsync(path, ct)).Sum(line => int.Parse(line.Split(',')[1])));
Console.WriteLine($"{totals.Length} invoices, {totals.Sum()} units");
