using static Automate.NET.Hosting.AutomateProcess;

foreach (var job in File.ReadLines("jobs.txt"))
{
    var check = await RunAsync("git", "config", "--file", job, "--type=int", "--get", "retry.limit");
    var limit = check.ExitCode switch
    {
        0 => check.StdOut.Trim(),
        1 => "3",
        _ => "invalid"
    };
    Console.WriteLine($"{job} retries={limit}");
}
