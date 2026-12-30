var version = File.ReadAllTextAsync("VERSION");
var files = File.ReadAllLinesAsync("manifest.txt");
await Task.WhenAll(version, files);
Console.WriteLine($"{version.Result.Trim()} ({files.Result.Length} files)");
