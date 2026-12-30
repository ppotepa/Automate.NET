using System.Net.Http.Json;

using var client = new HttpClient(new OfflineService());
try
{
    var jobs = await client.GetFromJsonAsync<int>("https://queue.invalid/count");
    Console.WriteLine(jobs);
}
catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
{
    Console.WriteLine("Retry later");
}
