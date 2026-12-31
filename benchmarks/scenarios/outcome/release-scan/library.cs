using static Automate.NET.Hosting.AutomateProcess;

var check = await RunAsync("git", "grep", "--no-index", "--no-color", "-l", "-F", "-e", "[internal]", "--", "*.md");
Console.WriteLine(check.ExitCode switch
{
    0 => "Hold release\n" + check.StdOut.TrimEnd(),
    1 => "Ready to publish",
    _ => "Scan failed"
});
