using static Automate.NET.Hosting.AutomateBatch;

var files = File.ReadAllLines("send.txt");
try
{
    var attachments = await MapAsync(files, 2, File.ReadAllBytesAsync);
    Console.WriteLine($"{attachments.Sum(data => data.Length)} bytes ready");
}
catch (FileNotFoundException ex)
{
    Console.WriteLine($"Missing {Path.GetFileName(ex.FileName)}");
}
