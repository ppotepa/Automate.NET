using static Automate.NET.Hosting.AutomateBatch;

var paths = await File.ReadAllLinesAsync("plan.txt");
var logs = await MapAsync(paths, 2, File.ReadAllLinesAsync);
var failures = 0;
for (var i = 0; i < paths.Length; i++)
{
    int failed = logs[i].Count(line => line.StartsWith("FAIL ", StringComparison.Ordinal));
    Console.WriteLine($"{Path.GetFileNameWithoutExtension(paths[i])}: {failed}/{logs[i].Length} failed");
    failures += failed;
}
Console.WriteLine(failures == 0 ? "Release allowed" : "Release blocked");
