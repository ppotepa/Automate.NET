using System.Text.Json;
using static Automate.NET.Hosting.AutomateJson;

try
{
    var policy = await ReadAsync<ExamPolicy>("policy.json");
    var rows = await File.ReadAllLinesAsync("scores.csv");
    var passed = rows.Select(row => row.Split(',')).Where(r => int.Parse(r[1]) >= policy.Minimum).Select(r => r[0]).ToArray();
    await File.WriteAllTextAsync("passed.txt", string.Join(", ", passed));
    Console.WriteLine($"{passed.Length} of {rows.Length} passed");
}
catch (JsonException)
{
    Console.WriteLine("Invalid scoring policy");
}
