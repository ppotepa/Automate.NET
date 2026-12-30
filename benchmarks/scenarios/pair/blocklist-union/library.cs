using static Automate.NET.Hosting.AutomateTasks;

using var client = new HttpClient(new RemoteList());
var (local, remote) = await BothAsync(() => File.ReadAllLinesAsync("local.txt"), () => client.GetStringAsync("https://policy.invalid/blocked"));
var blocked = local.Union(remote.Split(',')).Order(StringComparer.Ordinal);
Console.WriteLine(string.Join(", ", blocked));
