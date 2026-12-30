using static Automate.NET.Hosting.AutomateJson;

using var client = new HttpClient(new OfflineService());
try
{
    var jobs = await GetAsync<int>(client, "https://queue.invalid/count");
    Console.WriteLine(jobs);
}
catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
{
    Console.WriteLine("Retry later");
}
