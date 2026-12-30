var branch = await Git("branch --show-current");
var subject = await Git("log -1 --format=%s");
Console.WriteLine(subject.Contains("[skip ci]", StringComparison.OrdinalIgnoreCase) ? "skip" : branch switch
{
    "" => "verify",
    "main" => "stable",
    _ => "preview"
});
