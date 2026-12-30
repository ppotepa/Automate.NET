using System.Net.Http.Json;
using static Automate.NET.Hosting.AutomateTasks;

using var client = new HttpClient(new Inventory());
var (product, quantity) = await BothAsync(() => client.GetFromJsonAsync<Product>("https://shop.invalid/products/42;rev=2"), () => client.GetFromJsonAsync<int>("https://shop.invalid/orders/42"));
Console.WriteLine($"{product.Name}: {product.Price * quantity}");
