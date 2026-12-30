using static Automate.NET.Hosting.AutomateJson;
using static Automate.NET.Hosting.AutomateTasks;

var (approved, installed) = await BothAsync(() => File.ReadAllLinesAsync("approved.txt"), () => File.ReadAllLinesAsync("installed.txt"));
var install = approved.Except(installed).Order(StringComparer.Ordinal).ToArray();
var remove = installed.Except(approved).Order(StringComparer.Ordinal).ToArray();
await WriteAsync("plan.json", new { install, remove });
Console.WriteLine($"Install {install.Length}, remove {remove.Length}");
