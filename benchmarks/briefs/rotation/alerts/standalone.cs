var alerts = new SortedSet<string>(StringComparer.Ordinal);
await foreach (var line in File.ReadLinesAsync("alerts.txt"))
{
    var alert = line.Trim();
    if (alert.Length > 0)
        alerts.Add(alert);
}

foreach (var alert in alerts)
    await Console.Out.WriteLineAsync(alert);
