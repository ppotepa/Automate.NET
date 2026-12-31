using static Automate.NET.Hosting.AutomateProcess;

foreach (var path in File.ReadLines("snapshots.txt"))
{
    var check = await RunAsync("git", "-c", "core.autocrlf=false", "diff", "--no-index", "--quiet", "--", "schema.sql", path);
    var state = check.ExitCode switch
    {
        0 => "current",
        1 when check.StdErr.Length == 0 => "drift",
        _ => "unverified"
    };
    Console.WriteLine($"{path} {state}");
}
