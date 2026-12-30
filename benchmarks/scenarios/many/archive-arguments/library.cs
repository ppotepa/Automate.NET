string[] names = File.ReadAllLines("documents.txt");
var quoted = await GitEach(names, 2, name => ["rev-parse", "--sq-quote", name]);
Console.WriteLine(string.Join(' ', quoted));
