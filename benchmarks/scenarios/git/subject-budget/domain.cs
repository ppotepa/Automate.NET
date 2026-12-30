using Automate.NET.Git;

Console.WriteLine((await GitRepository.SnapshotAsync()).Subject.Length is > 0 and <= 72 ? "ok" : "review");
