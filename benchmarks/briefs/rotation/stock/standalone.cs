using System.Text.Json;

var json = await File.ReadAllTextAsync("stock.json");
var items = JsonSerializer.Deserialize<Item[]>(json)!;
var reorder = items.Where(item => item.Reserved > item.Stock)
    .OrderByDescending(item => (long)item.Reserved - item.Stock)
    .ThenBy(item => item.Sku, StringComparer.Ordinal)
    .Select(item => item.Sku)
    .ToArray();

await File.WriteAllBytesAsync("reorder.json", JsonSerializer.SerializeToUtf8Bytes(reorder));
await Console.Out.WriteLineAsync(reorder.Length.ToString());

record Item(string Sku, int Stock, int Reserved);
