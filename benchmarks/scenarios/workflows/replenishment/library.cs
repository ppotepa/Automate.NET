using static Automate.NET.Hosting.AutomateJson;

var stock = await ReadAsync<Stock[]>("stock.json");
var orders = stock.Where(s => s.OnHand + s.InTransit < s.Minimum)
    .OrderBy(s => s.Sku, StringComparer.Ordinal)
    .Select(s => new { s.Sku, Units = s.Target - s.OnHand - s.InTransit })
    .ToArray();
await WriteAsync("orders.json", orders);
Console.WriteLine($"Reorder {orders.Sum(o => o.Units)} units across {orders.Length} products");
