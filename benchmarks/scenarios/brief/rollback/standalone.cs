using System.Text.Json;

var approved = await ReadAsync("approved.json");
var deployed = await ReadAsync("deployed.json");
var newer = from current in deployed
            join target in approved on current.Name equals target.Name
            where Version.Parse(current.Version) > Version.Parse(target.Version)
            select current.Name;

var names = newer.Order(StringComparer.Ordinal).ToArray();
await File.WriteAllTextAsync("rollback.json", JsonSerializer.Serialize(names));
Console.WriteLine($"Rollback: {names.Length}");

static async Task<Release[]> ReadAsync(string path) =>
    JsonSerializer.Deserialize<Release[]>(await File.ReadAllTextAsync(path))!;
