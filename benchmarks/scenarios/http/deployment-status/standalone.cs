using System.Net.Http.Json;

using var client = new HttpClient(new Deployments());
var latest = await client.GetFromJsonAsync<Release>("https://deploy.invalid/latest");
var build = await client.GetFromJsonAsync<Build>(latest.BuildUrl);
Console.WriteLine($"{latest.Version}: {build.Status}");
