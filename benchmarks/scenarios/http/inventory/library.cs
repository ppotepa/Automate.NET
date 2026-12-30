using static Automate.NET.Hosting.AutomateJson;

using var client = new HttpClient(new Warehouse());
var item = await GetAsync<Product>(client, "https://warehouse.invalid/stock/32");
Console.WriteLine($"{item.Name}: {item.Quantity}");
