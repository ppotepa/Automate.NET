using System.Threading.Channels;

var queue = Channel.CreateBounded<int>(1);
using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
var counts = await Task.WhenAll(Publish(), Sum());
Console.WriteLine($"{counts[0]} shipments, {counts[1]} units");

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
