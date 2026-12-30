using System.Net.Http.Json;

using var client = new HttpClient(new Inventory());
var product = client.GetFromJsonAsync<Product>("https://shop.invalid/products/42;rev=2");
var quantity = client.GetFromJsonAsync<int>("https://shop.invalid/orders/42");
await Task.WhenAll(product, quantity);
Console.WriteLine($"{product.Result.Name}: {product.Result.Price * quantity.Result}");
