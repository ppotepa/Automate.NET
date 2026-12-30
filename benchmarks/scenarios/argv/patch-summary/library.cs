var added = 0;
var removed = 0;
foreach (var path in File.ReadLines("queue.txt"))
{
    var stats = await Git("apply", "--numstat", path);
    foreach (var row in stats.Split('\n'))
    {
        var fields = row.Split('\t');
        added += int.Parse(fields[0]);
        removed += int.Parse(fields[1]);
    }
}
Console.WriteLine($"+{added} -{removed}");
