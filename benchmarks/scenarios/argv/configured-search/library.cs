var config = File.ReadAllText("job.txt").Trim();
var path = await Git("config", "--file", config, "--get", "search.file");
var term = await Git("config", "--file", config, "--get", "search.text");
var label = await Git("config", "--file", config, "--default", "", "--get", "search.label");
var match = await Git("grep", "--no-index", "--no-color", "-h", "-F", "-e", term, "--", path);
Console.WriteLine(label + match);
