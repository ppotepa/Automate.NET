var mirror = new Mirror();
using var client = new HttpClient(mirror);
try
{
    var parts = await Task.WhenAll(client.GetStringAsync("https://mirror.invalid/version"), client.GetStringAsync("https://mirror.invalid/checksum"));
    Console.WriteLine(string.Join(" ", parts));
}
catch (HttpRequestException error) when (error.StatusCode == System.Net.HttpStatusCode.NotFound && mirror.ChecksumRead)
{
    Console.WriteLine("Incomplete release");
}
