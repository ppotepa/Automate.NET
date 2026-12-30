using System.Text.Json;

try
{
    var profile = JsonSerializer.Deserialize<Profile>(await File.ReadAllTextAsync("profile.json"));
    Console.WriteLine(profile.Channel);
}
catch (FileNotFoundException)
{
    Console.WriteLine("local");
}
