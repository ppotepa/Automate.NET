using System.Diagnostics;

var team = await GetSettingAsync("issue.team");
if (team is null) return 1;
var number = await GetSettingAsync("issue.number");
if (number is null) return 1;
var urgent = await GetSettingAsync("issue.urgent", asBool: true);
if (urgent is null) return 1;

var priority = urgent == "true" ? "urgent" : "normal";
await Console.Out.WriteLineAsync($"{team} #{number} {priority}");
return 0;

static async Task<string?> GetSettingAsync(string key, bool asBool = false)
{
    var start = new ProcessStartInfo("git")
    {
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        StandardOutputEncoding = System.Text.Encoding.UTF8,
        ArgumentList = { "config", "--file", "issue settings.ini" }
    };
    if (asBool) start.ArgumentList.Add("--type=bool");
    start.ArgumentList.Add("--get");
    start.ArgumentList.Add(key);

    using var git = Process.Start(start);
    if (git is null) return null;

    var output = git.StandardOutput.ReadToEndAsync();
    var discardErrors = git.StandardError.BaseStream.CopyToAsync(Stream.Null);
    await Task.WhenAll(output, discardErrors, git.WaitForExitAsync());
    return git.ExitCode == 0 ? (await output).Trim() : null;
}
