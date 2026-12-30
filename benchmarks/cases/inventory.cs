var files = new DirectoryInfo("demo").EnumerateFiles("*", SearchOption.AllDirectories);
foreach (var file in files.OrderByDescending(f => f.Length).ThenBy(f => f.Name).Take(3))
    Console.WriteLine($"{file.Name} {file.Length}");
