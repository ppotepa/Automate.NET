using System.Text.Json;

static string Emphasize(string value) => value.ToUpperInvariant();

Console.WriteLine("Automate.NET language showcase");
var mission = (await File.ReadAllLinesAsync("demo/data/mission.txt"))
    .Select(line => line.Trim().ToUpperInvariant()).ToArray();
Console.WriteLine($"Loaded {mission.Length} mission lines:");
foreach (var line in mission) Console.WriteLine($"  {line}");

using var scorecard = JsonDocument.Parse("""{"stability":9,"clarity":10,"speed":8,"composability":10,"tooling":9}""");
var properties = scorecard.RootElement.EnumerateObject().ToArray();
var headlines = properties.OrderBy(p => p.Name).Take(4);
Console.WriteLine(properties.Length >= 5
    ? "The scorecard is complete."
    : "The scorecard needs more dimensions.");

Console.WriteLine("Headline dimensions, processed with bounded parallelism:");
Parallel.ForEach(headlines, new ParallelOptions { MaxDegreeOfParallelism = 2 },
    p => Console.WriteLine($"  {Emphasize(p.Name)} = {p.Value}"));

var release = new Release("Aurora", "preview", 96);
Console.WriteLine($"Candidate: {release.Name} / {release.Channel} / score {release.Score}");

try
{
    await File.ReadAllLinesAsync("demo/data/optional-note.txt");
    Console.WriteLine("Optional note loaded.");
}
catch (IOException)
{
    Console.WriteLine("Optional note is absent; the showcase recovered cleanly.");
}
finally
{
    Console.WriteLine("Showcase complete.");
}

foreach (var item in properties.Skip(properties.Length)) Console.WriteLine(item.Name);

record Release(string Name, string Channel, int Score);
