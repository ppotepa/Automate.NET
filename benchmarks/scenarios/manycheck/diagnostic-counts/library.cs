var alerts = await File.ReadAllLinesAsync("watch.txt");
var counts = await GitEach(alerts, 2, alert => ["grep", "--no-index", "-chF", "-e", alert, "--", "build.txt"]);
for (int i = 0; i < alerts.Length; i++)
    Console.WriteLine($"{alerts[i]}: {counts[i]}");
