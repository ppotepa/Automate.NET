using static Automate.NET.Hosting.AutomateProcess;

const string file = "release settings.ini";
var enabled = await CaptureAsync("git", "config", "--file", file, "--bool", "--get", "release.enabled");
if (!bool.Parse(enabled))
{
    Console.WriteLine("Disabled");
    return;
}

var branch = await CaptureAsync("git", "config", "--file", file, "--get", "release.branch");
Console.WriteLine(await CaptureAsync("git", "check-ref-format", "--normalize", $"refs/heads/{branch}"));
