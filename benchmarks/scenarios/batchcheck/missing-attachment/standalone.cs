var files = File.ReadAllLines("send.txt");
try
{
    var attachments = new byte[files.Length][];
    await Parallel.ForAsync(0, files.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 },
        async (i, ct) => attachments[i] = await File.ReadAllBytesAsync(files[i], ct));
    Console.WriteLine($"{attachments.Sum(data => data.Length)} bytes ready");
}
catch (FileNotFoundException ex)
{
    Console.WriteLine($"Missing {Path.GetFileName(ex.FileName)}");
}
