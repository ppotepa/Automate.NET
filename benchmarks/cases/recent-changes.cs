var changes = await Git("log -5 --format=%s");
var files = await Git("show --stat --format= HEAD");
Console.WriteLine(changes);
Console.WriteLine(files);
