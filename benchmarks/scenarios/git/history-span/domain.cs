using Automate.NET.Git;

var report = await GitRepository.SnapshotAsync();
Console.WriteLine(report.LastDay.DayNumber - report.FirstDay.DayNumber);
