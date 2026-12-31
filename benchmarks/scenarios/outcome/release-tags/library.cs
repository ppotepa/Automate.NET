using static Automate.NET.Hosting.AutomateProcess;

foreach (var tag in File.ReadLines("candidates.txt"))
{
    var check = await RunAsync("git", "check-ref-format", $"refs/tags/{tag}");
    if (check.ExitCode == 1) continue;
    Console.WriteLine(check.ExitCode == 0 ? tag : "Validation failed");
    return;
}
Console.WriteLine("No usable tag");
