using static Automate.NET.Hosting.AutomateBatch;

using var client = new HttpClient(new StatusApi()) { BaseAddress = new Uri("https://stock.invalid/") };
string[] services = ["archive", "pricing", "inventory", "orders"];
var states = await MapAsync(services, 2, client.GetStringAsync);
foreach (var (service, state) in services.Zip(states))
    Console.WriteLine($"{service}: {state}");
