var lists = await Task.WhenAll(File.ReadAllLinesAsync("contacts.txt"), File.ReadAllLinesAsync("opt-out.txt"));
var recipients = lists[0].Where(s => !string.IsNullOrWhiteSpace(s))
    .Except(lists[1], StringComparer.OrdinalIgnoreCase)
    .ToArray();
await File.WriteAllTextAsync("to.txt", string.Join(", ", recipients));
Console.WriteLine($"Recipients: {recipients.Length}");
