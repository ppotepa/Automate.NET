var lines = await File.ReadAllLinesAsync("alerts.txt");
var alerts = lines
    .Select(line => line.Trim())
    .Where(line => line.Length > 0)
    .Distinct(StringComparer.Ordinal)
    .Order(StringComparer.Ordinal);

foreach (var alert in alerts)
    await Console.Out.WriteLineAsync(alert);
