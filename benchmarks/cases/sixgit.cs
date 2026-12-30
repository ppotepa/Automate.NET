var branch = await Git("rev-parse --abbrev-ref HEAD");
var head = await Git("log -1 --format=%h");
var headSubject = await Git("log -1 --format=%s");
var commitText = await Git("rev-list --count HEAD");
var firstDay = await Git("log --max-parents=0 --format=%as HEAD");
var lastDay = await Git("log -1 --format=%as");
Console.WriteLine($"{branch} {head} {headSubject} {commitText} {firstDay} {lastDay}");
