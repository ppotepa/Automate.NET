var partitions = Directory.EnumerateFiles(".", "*.orders");
var total = 0;
await Parallel.ForEachAsync(partitions, new ParallelOptions { MaxDegreeOfParallelism = 3 },
    async (file, ct) => Interlocked.Add(ref total, (await File.ReadAllLinesAsync(file, ct)).Length));
Console.WriteLine(total);
