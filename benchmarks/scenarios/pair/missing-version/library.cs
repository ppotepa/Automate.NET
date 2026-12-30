using static Automate.NET.Hosting.AutomateTasks;

var mirror = new Mirror();
using var client = new HttpClient(mirror);
try
{
    var (version, checksum) = await BothAsync(() => client.GetStringAsync("https://mirror.invalid/version"), () => client.GetStringAsync("https://mirror.invalid/checksum"));
    Console.WriteLine($"{version} {checksum}");
}
catch (HttpRequestException error) when (error.StatusCode == System.Net.HttpStatusCode.NotFound && mirror.ChecksumRead)
{
    Console.WriteLine("Incomplete release");
}
