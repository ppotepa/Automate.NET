using System.Net.Http.Json;
using System.Text.Json;

using var client = new HttpClient(new Warehouse()) { BaseAddress = new Uri("https://stock.invalid/") };
var order = JsonSerializer.Deserialize<Order>(await File.ReadAllTextAsync("request.json"));
var stock = await client.GetFromJsonAsync<Stock>(order.Sku);
var count = Math.Max(0, order.Target - stock.Available);
await File.WriteAllTextAsync("order.json", JsonSerializer.Serialize(new { order.Sku, Count = count }));
Console.WriteLine($"{stock.Label}: {count} to order");
