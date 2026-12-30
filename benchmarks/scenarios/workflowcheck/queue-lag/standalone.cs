using System.Text.Json;

var paths = await File.ReadAllLinesAsync("queues.txt");
var queues = new QueueState[paths.Length];
await Parallel.ForAsync(0, paths.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 },
    async (i, ct) => queues[i] = JsonSerializer.Deserialize<QueueState>(await File.ReadAllTextAsync(paths[i], ct)));
var busiest = queues.MaxBy(q => q.Received - q.Processed);
Console.WriteLine($"{queues.Sum(q => q.Received - q.Processed)} pending, busiest {busiest.Region}");
