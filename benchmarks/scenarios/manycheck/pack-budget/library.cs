var nodes = await File.ReadAllLinesAsync("workers.txt");
var sizes = await GitEach(nodes, 3, node => ["config", "--no-includes", "--file", node, "--int", "--get", "pack.windowMemory"]);
var bytes = sizes.Select(long.Parse).ToArray();
for (int i = 0; i < nodes.Length; i++)
    Console.WriteLine($"{Path.GetFileNameWithoutExtension(nodes[i])}: {bytes[i] >> 20} MiB");
Console.WriteLine($"Total per thread across workers: {bytes.Sum() >> 20} MiB");
