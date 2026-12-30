using static Automate.NET.Hosting.AutomateJson;

using var client = new HttpClient(new ReleaseServer());
var installed = Version.Parse(await File.ReadAllTextAsync("installed.txt"));
Release latest;
try
{
    latest = await GetAsync<Release>(client, "https://releases.invalid/latest.json");
}
catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.NotFound)
{
    Console.WriteLine("Using cached release");
    latest = await ReadAsync<Release>("cache.json");
}
Console.WriteLine(Version.Parse(latest.Version) > installed ? $"Upgrade to {latest.Version}" : "Up to date");
