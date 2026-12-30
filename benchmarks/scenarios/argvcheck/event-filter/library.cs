var filter = args.FirstOrDefault() ?? "";
var count = await Git("grep", "--no-index", "-chF", "-e", filter, "--", "events.txt");
Console.WriteLine($"{count} events");
