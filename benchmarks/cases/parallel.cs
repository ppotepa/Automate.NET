string[] paths = ["demo/hello.auto", "demo/records.auto", "demo/pipeline.auto"];
var counts = new int[paths.Length];
await Parallel.ForEachAsync(Enumerable.Range(0, paths.Length),
    new ParallelOptions { MaxDegreeOfParallelism = 2 },
    async (i, ct) => counts[i] = (await File.ReadAllLinesAsync(paths[i], ct)).Length);
foreach (var n in counts) Console.WriteLine(n);
