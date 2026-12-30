using System.Net.Http.Json;
using System.Text.Json;

using var client = new HttpClient(new ReleaseServer());
var installed = Version.Parse(await File.ReadAllTextAsync("installed.txt"));
Release latest;
try
{
    latest = await client.GetFromJsonAsync<Release>("https://releases.invalid/latest.json") ?? throw new JsonException();
}
catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.NotFound)
{
    Console.WriteLine("Using cached release");
    latest = JsonSerializer.Deserialize<Release>(await File.ReadAllTextAsync("cache.json")) ?? throw new JsonException();
}
Console.WriteLine(Version.Parse(latest.Version) > installed ? $"Upgrade to {latest.Version}" : "Up to date");
