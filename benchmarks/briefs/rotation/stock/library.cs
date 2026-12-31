using Automate.NET.Hosting;

var items = await AutomateJson.ReadAsync<Item[]>("stock.json");
var reorder = items!
    .Where(item => item.Reserved > item.Stock)
    .OrderByDescending(item => (long)item.Reserved - item.Stock)
    .ThenBy(item => item.Sku, StringComparer.Ordinal)
    .Select(item => item.Sku)
    .ToArray();

await AutomateJson.WriteAsync("reorder.json", reorder);
await Console.Out.WriteLineAsync(reorder.Length.ToString());

record Item(string Sku, int Stock, int Reserved);
