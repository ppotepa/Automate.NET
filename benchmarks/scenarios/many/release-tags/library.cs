string[] files = ["worker.ini", "web front.ini", "api.ini"];
var tags = await GitEach(files, 3, file => ["config", "--file", file, "--get", "release.tag"]);
Console.WriteLine(string.Join(" | ", tags));
