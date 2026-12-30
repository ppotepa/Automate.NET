using static Automate.NET.Hosting.AutomateTasks;

try
{
    var (sales, returns) = await BothAsync(() => File.ReadAllLinesAsync("sales.csv"), () => File.ReadAllLinesAsync("returns.csv"));
    Console.WriteLine($"{sales.Length + returns.Length} rows");
}
catch (FileNotFoundException error)
{
    Console.WriteLine($"Missing {Path.GetFileName(error.FileName)}");
}
