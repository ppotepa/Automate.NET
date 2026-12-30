var partitions = Directory.EnumerateFiles(".", "*.orders");
long total = 0;
await Parallel.ForEachAsync(partitions, new ParallelOptions { MaxDegreeOfParallelism = 3 },
    async (file, ct) => Interlocked.Add(ref total, (await File.ReadAllLinesAsync(file, ct)).LongLength));
Console.WriteLine(total);
