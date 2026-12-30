using Automate.NET.Git;

var report = await GitRepository.SnapshotAsync();
Console.WriteLine($"{report.LastDay:O}-{report.Head}.{report.CommitCount}");
