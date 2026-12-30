using System.Net.Http.Json;

using var client = new HttpClient(new Warehouse());
var item = await client.GetFromJsonAsync<Product>("https://warehouse.invalid/stock/32");
Console.WriteLine($"{item.Name}: {item.Quantity}");
