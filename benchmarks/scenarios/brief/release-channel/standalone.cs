using System.Diagnostics;

const string config = "release settings.ini";
if (!bool.Parse(await Git("config", "--file", config, "--bool", "--get", "release.enabled")))
{
    Console.WriteLine("Disabled");
    return;
}

var branch = await Git("config", "--file", config, "--get", "release.branch");
Console.WriteLine(await Git("check-ref-format", "--normalize", "refs/heads/" + branch));

static async Task<string> Git(params string[] arguments)
{
    var info = new ProcessStartInfo("git")
    {
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };
    foreach (var argument in arguments)
        info.ArgumentList.Add(argument);

    using var process = Process.Start(info)!;
    var output = process.StandardOutput.ReadToEndAsync();
    await Task.WhenAll(output, process.StandardError.ReadToEndAsync(), process.WaitForExitAsync());
    if (process.ExitCode != 0)
        Environment.Exit(process.ExitCode);
    return (await output).Trim();
}
