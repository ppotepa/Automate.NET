var branches = new SortedSet<string>(StringComparer.Ordinal);
foreach (var reference in File.ReadLines("refs.txt"))
{
    var canonical = await Git("check-ref-format", "--normalize", reference);
    branches.Add(canonical);
}
Console.WriteLine(string.Join(", ", branches));
