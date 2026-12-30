var lists = await Task.WhenAll(File.ReadAllLinesAsync("ordered.txt"), File.ReadAllLinesAsync("received.txt"));
foreach (var id in lists[0].Except(lists[1]).Order(StringComparer.Ordinal))
    Console.WriteLine(id);
