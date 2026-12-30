using System.Threading.Channels;
using static Automate.NET.Hosting.AutomateTasks;

var queue = Channel.CreateBounded<int>(1);
using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
var (rows, total) = await BothAsync(() => Publish(), () => Sum());
Console.WriteLine($"{rows} shipments, {total} units");

async Task<int> Publish()
{
    var rows = await File.ReadAllLinesAsync("shipments.txt", limit.Token);
    foreach (var row in rows)
        await queue.Writer.WriteAsync(int.Parse(row), limit.Token);
    queue.Writer.Complete();
    return rows.Length;
}

async Task<int> Sum()
{
    var total = 0;
    await foreach (var value in queue.Reader.ReadAllAsync(limit.Token))
        total += value;
    return total;
}
