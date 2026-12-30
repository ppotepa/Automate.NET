using static Automate.NET.Hosting.AutomateJson;

using var stop = new CancellationTokenSource();
using var client = new HttpClient(new CancelDownload(stop));
try
{
    var bytes = await GetAsync<int>(client, "https://mirror.invalid/size", stop.Token);
    Console.WriteLine(bytes);
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Console.WriteLine("Canceled");
}
