try
{
    var batches = await Task.WhenAll(File.ReadAllLinesAsync("sales.csv"), File.ReadAllLinesAsync("returns.csv"));
    Console.WriteLine($"{batches[0].Length + batches[1].Length} rows");
}
catch (FileNotFoundException error)
{
    Console.WriteLine($"Missing {Path.GetFileName(error.FileName)}");
}
