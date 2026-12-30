using System.Text.RegularExpressions;

var readme = await File.ReadAllTextAsync("README.md");
var links = Regex.Matches(readme, @"\]\((docs/[^)#]+)");
Console.WriteLine(links.Count(link => File.Exists(link.Groups[1].Value)));
