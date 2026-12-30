Console.WriteLine((await Git("log -1 --format=%s")).Length is > 0 and <= 72 ? "ok" : "review");
