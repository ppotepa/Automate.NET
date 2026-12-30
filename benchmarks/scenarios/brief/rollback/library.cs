using static Automate.NET.Hosting.AutomateJson;

var approved = await ReadAsync<Release[]>("approved.json");
var deployed = await ReadAsync<Release[]>("deployed.json");
var names = (from d in deployed
             join a in approved on d.Name equals a.Name
             where Version.Parse(d.Version) > Version.Parse(a.Version)
             select d.Name).Order(StringComparer.Ordinal).ToArray();

await WriteAsync("rollback.json", names);
Console.WriteLine($"Rollback: {names.Length}");
