var files = await File.ReadAllLinesAsync("dispatch.txt");
var notices = new string[files.Length];
await Parallel.ForAsync(0, files.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 },
    async (i, ct) => notices[i] = await File.ReadAllTextAsync(files[i], ct));
foreach (var notice in notices)
    Console.WriteLine(notice.Trim());
