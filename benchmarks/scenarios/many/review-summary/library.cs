string[] notes = ["cache.txt", "billing note.txt", "runtime.txt"];
var records = await GitEach(notes, 2, note => ["-c", "trailer.separators=:", "interpret-trailers", "--parse", "--", note]);
var teams = records.SelectMany(text => text.Split('\n', StringSplitOptions.TrimEntries))
    .Where(line => line.StartsWith("Review: ", StringComparison.Ordinal))
    .GroupBy(line => line[8..]);
foreach (var team in teams.OrderBy(group => group.Key, StringComparer.Ordinal))
    Console.WriteLine($"{team.Key}: {team.Count()}");
