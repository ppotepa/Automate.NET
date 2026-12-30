var files = await File.ReadAllLinesAsync("upload.txt");
var hashes = await GitEach(files, 2, file => ["hash-object", "--no-filters", "--", file]);
var originals = new Dictionary<string, string>();
for (int i = 0; i < files.Length; i++)
    if (!originals.TryAdd(hashes[i], files[i]))
        Console.WriteLine($"{files[i]} matches {originals[hashes[i]]}");
