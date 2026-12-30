using var client = new HttpClient(new StatusApi()) { BaseAddress = new Uri("https://stock.invalid/") };
string[] services = ["archive", "pricing", "inventory", "orders"];
var states = new string[services.Length];
await Parallel.ForAsync(0, services.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 },
    async (i, ct) => states[i] = await client.GetStringAsync(services[i], ct));
foreach (var (service, state) in services.Zip(states))
    Console.WriteLine($"{service}: {state}");
