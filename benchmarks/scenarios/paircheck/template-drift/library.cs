using static Automate.NET.Hosting.AutomateTasks;

var (published, staging) = await BothAsync(() => File.ReadAllTextAsync("published.txt"), () => File.ReadAllTextAsync("staging.txt"));
Console.WriteLine(published == staging ? "in sync" : "changed");
