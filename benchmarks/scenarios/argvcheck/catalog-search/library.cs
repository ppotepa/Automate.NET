var phrase = (await File.ReadAllTextAsync("search.txt")).Trim();
var catalog = new DirectoryInfo(".").GetFiles("*.csv").Single().Name;
Console.WriteLine(await Git("grep", "--no-index", "-hF", "-e", phrase, "--", catalog));
