var pattern = File.ReadAllText("watch.txt").Trim();
var total = 0;
foreach (var path in Directory.EnumerateFiles(".", "*.events"))
{
    var hits = await Git("grep", "--no-index", "-h", "-c", "-F", "-e", pattern, "--", path);
    total += int.Parse(hits);
}
Console.WriteLine($"{total} matching events");
