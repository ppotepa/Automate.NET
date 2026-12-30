using var client = new HttpClient(new RemoteList());
var local = File.ReadAllLinesAsync("local.txt");
var remote = client.GetStringAsync("https://policy.invalid/blocked");
await Task.WhenAll(local, remote);
var blocked = local.Result.Union(remote.Result.Split(',')).Order(StringComparer.Ordinal);
Console.WriteLine(string.Join(", ", blocked));
