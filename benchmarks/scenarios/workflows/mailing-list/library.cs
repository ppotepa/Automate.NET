using static Automate.NET.Hosting.AutomateTasks;

var (emails, optOut) = await BothAsync(() => File.ReadAllLinesAsync("contacts.txt"), () => File.ReadAllLinesAsync("opt-out.txt"));
var recipients = emails.Where(s => !string.IsNullOrWhiteSpace(s))
    .Except(optOut, StringComparer.OrdinalIgnoreCase)
    .ToArray();
await File.WriteAllTextAsync("to.txt", string.Join(", ", recipients));
Console.WriteLine($"Recipients: {recipients.Length}");
