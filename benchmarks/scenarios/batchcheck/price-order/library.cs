using System.Net.Http.Json;
using static Automate.NET.Hosting.AutomateBatch;

using var client = new HttpClient(new Prices()) { BaseAddress = new Uri("https://quotes.invalid/") };
string[] codes = ["plum", "fig", "pear", "fig", "apple"];
var quotes = await MapAsync(codes, 2, client.GetFromJsonAsync<Quote>);
Console.WriteLine(string.Join(", ", quotes.Select(q => $"{q.Fruit} {q.Price}")));
