var candidates = (await File.ReadAllLinesAsync("branches.txt")).Select(b => "refs/heads/" + b).ToArray();
var names = await GitEach(candidates, 3, name => ["check-ref-format", "--normalize", name]);
foreach (var branch in names.Distinct())
    Console.WriteLine(branch);
