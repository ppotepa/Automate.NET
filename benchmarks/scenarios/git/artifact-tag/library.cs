var revision = await Git("log -1 --format=%as-%h");
var count = await Git("rev-list --count HEAD");
Console.WriteLine($"{revision}.{count}");
