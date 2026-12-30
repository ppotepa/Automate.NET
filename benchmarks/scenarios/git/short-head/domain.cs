using Automate.NET.Git;

Console.WriteLine((await GitRepository.SnapshotAsync()).Head);
