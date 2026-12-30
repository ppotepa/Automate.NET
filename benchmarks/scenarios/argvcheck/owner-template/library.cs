var profile = new DirectoryInfo(".").GetFiles("*.ini").Single().Name;
Console.WriteLine(await Git("config", "--file", profile, "--default", "$USER", "--get", "owner.display"));
