using static Automate.NET.Hosting.AutomateJson;

using var client = new HttpClient(new Deployments());
var latest = await GetAsync<Release>(client, "https://deploy.invalid/latest");
var build = await GetAsync<Build>(client, latest.BuildUrl);
Console.WriteLine($"{latest.Version}: {build.Status}");
