using static Automate.NET.Hosting.AutomateTasks;

var (intro, notes) = await BothAsync(() => File.ReadAllTextAsync("intro.txt"), () => File.ReadAllTextAsync("notes.txt"));
Console.Write(intro + notes);
