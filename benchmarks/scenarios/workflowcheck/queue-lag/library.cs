using static Automate.NET.Hosting.AutomateBatch;
using static Automate.NET.Hosting.AutomateJson;

var paths = await File.ReadAllLinesAsync("queues.txt");
var queues = await MapAsync(paths, 2, (path, ct) => ReadAsync<QueueState>(path, ct));
var busiest = queues.MaxBy(q => q.Received - q.Processed);
Console.WriteLine($"{queues.Sum(q => q.Received - q.Processed)} pending, busiest {busiest.Region}");
