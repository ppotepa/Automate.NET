static Task<string[]> GitEach(string[] items, int limit, Func<string, string[]> args) =>
    Automate.NET.Hosting.AutomateBatch.MapAsync(items, limit,
        (item, ct) => Automate.NET.Hosting.AutomateProcess.CaptureAsync("git", ct, args(item)));
