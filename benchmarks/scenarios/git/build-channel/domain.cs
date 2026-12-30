using Automate.NET.Git;

var report = await GitRepository.SnapshotAsync();
Console.WriteLine(report.Subject.Contains("[skip ci]", StringComparison.OrdinalIgnoreCase) ? "skip" : report.Branch switch
{
    null => "verify",
    "main" => "stable",
    _ => "preview"
});
