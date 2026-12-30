var rows = new[] { "build,18", "test,42", "pack,9" };
var times = rows.Select(row => row.Split(',')).ToDictionary(fields => fields[0], fields => int.Parse(fields[1]));
Console.WriteLine($"{times.MaxBy(pair => pair.Value).Key}: {times.Values.Sum()}s total");
