var files = File.ReadAllLines("invoices.txt");
var totals = new int[files.Length];
await Parallel.ForAsync(0, files.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 },
    async (i, ct) => totals[i] = (await File.ReadAllLinesAsync(files[i], ct)).Sum(line => int.Parse(line.Split(',')[1])));
Console.WriteLine($"{totals.Length} invoices, {totals.Sum()} units");
