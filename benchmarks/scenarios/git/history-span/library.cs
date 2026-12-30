var roots = await Git("log --max-parents=0 --format=%as HEAD");
var last = await Git("log -1 --format=%as");
var first = roots.Split('\n').Min(day => DateOnly.ParseExact(day.Trim(), "O"));
Console.WriteLine(DateOnly.ParseExact(last, "O").DayNumber - first.DayNumber);
