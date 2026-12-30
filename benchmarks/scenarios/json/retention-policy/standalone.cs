using System.Text.Json;

var policy = JsonSerializer.Deserialize<Retention>(await File.ReadAllTextAsync("retention.json"));
if (policy.Days is < 1 or > 90)
    throw new InvalidDataException("Invalid retention period");
Console.WriteLine($"{policy.Folder}: {policy.Days} days");
