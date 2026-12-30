using System.Text.Json;

var stock = JsonSerializer.Deserialize<Stock[]>(await File.ReadAllTextAsync("stock.json")) ?? throw new JsonException();
var orders = stock.Where(s => s.OnHand + s.InTransit < s.Minimum)
    .OrderBy(s => s.Sku, StringComparer.Ordinal)
    .Select(s => new { s.Sku, Units = s.Target - s.OnHand - s.InTransit })
    .ToArray();
await File.WriteAllTextAsync("orders.json", JsonSerializer.Serialize(orders));
Console.WriteLine($"Reorder {orders.Sum(o => o.Units)} units across {orders.Length} products");
