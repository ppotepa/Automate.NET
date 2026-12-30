using static Automate.NET.Hosting.AutomateJson;

var policy = await ReadAsync<Retention>("retention.json");
if (policy.Days is < 1 or > 90)
    throw new InvalidDataException("Invalid retention period");
Console.WriteLine($"{policy.Folder}: {policy.Days} days");
