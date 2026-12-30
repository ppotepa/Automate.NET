var reviewers = new SortedSet<string>(StringComparer.Ordinal);
foreach (var path in Directory.EnumerateFiles(".", "*.msg"))
{
    var trailers = await Git("interpret-trailers", "--parse", path);
    foreach (var line in trailers.Split('\n'))
        if (line.StartsWith("Reviewed-by:", StringComparison.Ordinal))
            reviewers.Add(line.Split(':', 2)[1].Trim());
}
Console.WriteLine(string.Join(", ", reviewers));
