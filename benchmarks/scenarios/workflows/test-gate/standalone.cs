var paths = await File.ReadAllLinesAsync("plan.txt");
var logs = new string[paths.Length][];
await Parallel.ForAsync(0, paths.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 },
    async (i, ct) => logs[i] = await File.ReadAllLinesAsync(paths[i], ct));
var failures = 0;
for (var i = 0; i < paths.Length; i++)
{
    int failed = logs[i].Count(line => line.StartsWith("FAIL ", StringComparison.Ordinal));
    Console.WriteLine($"{Path.GetFileNameWithoutExtension(paths[i])}: {failed}/{logs[i].Length} failed");
    failures += failed;
}
Console.WriteLine(failures == 0 ? "Release allowed" : "Release blocked");
