using static Automate.NET.Hosting.AutomateTasks;

var (version, files) = await BothAsync(() => File.ReadAllTextAsync("VERSION"), () => File.ReadAllLinesAsync("manifest.txt"));
Console.WriteLine($"{version.Trim()} ({files.Length} files)");
