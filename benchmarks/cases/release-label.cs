var version = await Git("describe --always --tags");
var count = await Git("rev-list --count HEAD");
Console.WriteLine($"{version}+build.{count}");
