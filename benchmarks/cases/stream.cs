using var input = File.OpenRead("demo/data/mission.txt");
using var buffer = new MemoryStream();
await input.CopyToAsync(buffer);
Console.WriteLine(buffer.Length);
