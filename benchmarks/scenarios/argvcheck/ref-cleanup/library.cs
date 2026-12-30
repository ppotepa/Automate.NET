var candidate = (await File.ReadAllTextAsync("candidate.txt")).Trim();
Console.WriteLine(await Git("check-ref-format", "--normalize", candidate));
