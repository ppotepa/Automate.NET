string[] patches = ["catalog.diff", "feed.diff", "portal.diff"];
var changes = await GitEach(patches, 3, patch => ["apply", "--numstat", "--", patch]);
var totals = changes.Select(row => row.Split('\t')).ToArray();
Console.WriteLine($"+{totals.Sum(row => int.Parse(row[0]))} -{totals.Sum(row => int.Parse(row[1]))}");
