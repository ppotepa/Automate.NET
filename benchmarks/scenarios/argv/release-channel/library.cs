var section = "channel." + File.ReadAllText("profile.txt").Trim();
var nameKey = section + ".name";
var flagKey = section + ".enabled";
var name = await Git("config", "--file", "release prefs.ini", "--get", nameKey);
var enabled = await Git("config", "--file", "release prefs.ini", "--type=bool", "--get", flagKey);
Console.WriteLine(bool.Parse(enabled) ? name : "disabled");
