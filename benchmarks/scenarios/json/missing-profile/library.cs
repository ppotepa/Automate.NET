using static Automate.NET.Hosting.AutomateJson;

try
{
    var profile = await ReadAsync<Profile>("profile.json");
    Console.WriteLine(profile.Channel);
}
catch (FileNotFoundException)
{
    Console.WriteLine("local");
}
