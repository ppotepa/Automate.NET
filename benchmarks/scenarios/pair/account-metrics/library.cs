using static Automate.NET.Hosting.AutomateTasks;

var rows = await File.ReadAllLinesAsync("accounts.csv");
var (active, teams) = await BothAsync(() => Task.Run(() => rows.Count(row => row.EndsWith(",active", StringComparison.Ordinal))), () => Task.Run(() => rows.Select(row => row.Split(',')[1]).Distinct().Count()));
Console.WriteLine($"Active: {active}, teams: {teams}");
