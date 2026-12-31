using Automate.NET.Hosting;

static Task<string> GitConfig(params string[] args) =>
    AutomateProcess.CaptureAsync("git", ["config", "--file", "issue settings.ini", .. args]);

var team = await GitConfig("--get", "issue.team");
var number = await GitConfig("--get", "issue.number");
var urgent = await GitConfig("--type=bool", "--get", "issue.urgent");
var priority = urgent == "true" ? "urgent" : "normal";
await Console.Out.WriteLineAsync($"{team} #{number} {priority}");
