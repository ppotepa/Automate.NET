using System.Text.Json;

var branch = await Git("branch --show-current");
var roots = await Git("log --max-parents=0 --format=%as HEAD");
var manifest = new
{
    Branch = branch == "" ? null : branch,
    Head = await Git("log -1 --format=%h"),
    Subject = await Git("log -1 --format=%s"),
    CommitCount = long.Parse(await Git("rev-list --count HEAD")),
    FirstDay = roots.Split('\n', StringSplitOptions.TrimEntries).Min(StringComparer.Ordinal),
    LastDay = await Git("log -1 --format=%as")
};
Console.WriteLine(JsonSerializer.Serialize(manifest));
