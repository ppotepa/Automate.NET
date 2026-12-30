var rows = await File.ReadAllLinesAsync("accounts.csv");
var metrics = await Task.WhenAll(
    Task.Run(() => rows.Count(row => row.EndsWith(",active", StringComparison.Ordinal))),
    Task.Run(() => rows.Select(row => row.Split(',')[1]).Distinct().Count()));
Console.WriteLine($"Active: {metrics[0]}, teams: {metrics[1]}");
