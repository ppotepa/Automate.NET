using System.Net.Http.Json;

using var stop = new CancellationTokenSource();
using var client = new HttpClient(new CancelDownload(stop));
try
{
    var bytes = await client.GetFromJsonAsync<int>("https://mirror.invalid/size", stop.Token);
    Console.WriteLine(bytes);
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Console.WriteLine("Canceled");
}
