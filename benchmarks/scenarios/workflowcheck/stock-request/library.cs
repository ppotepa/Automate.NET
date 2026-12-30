using static Automate.NET.Hosting.AutomateJson;

using var client = new HttpClient(new Warehouse()) { BaseAddress = new Uri("https://stock.invalid/") };
var order = await ReadAsync<Order>("request.json");
var stock = await GetAsync<Stock>(client, order.Sku);
var count = Math.Max(0, order.Target - stock.Available);
await WriteAsync("order.json", new { order.Sku, Count = count });
Console.WriteLine($"{stock.Label}: {count} to order");
