string[] names = File.ReadAllLines("branches.txt");
var targets = await GitEach(names, 2, name => ["check-ref-format", "--normalize", name]);
Console.WriteLine(string.Join(", ", targets.Distinct(StringComparer.Ordinal)));
