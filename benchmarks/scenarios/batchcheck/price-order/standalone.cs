using System.Net.Http.Json;

using var client = new HttpClient(new Prices()) { BaseAddress = new Uri("https://quotes.invalid/") };
string[] codes = ["plum", "fig", "pear", "fig", "apple"];
var quotes = new Quote[codes.Length];
await Parallel.ForAsync(0, codes.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 },
    async (i, ct) => quotes[i] = await client.GetFromJsonAsync<Quote>(codes[i], ct));
Console.WriteLine(string.Join(", ", quotes.Select(q => $"{q.Fruit} {q.Price}")));
