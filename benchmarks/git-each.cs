static async Task<string[]> GitEach(string[] items, int limit, Func<string, string[]> args)
{
    var output = new string[items.Length];
    await Parallel.ForAsync(0, items.Length, new ParallelOptions { MaxDegreeOfParallelism = limit }, async (i, ct) =>
    {
        var info = new System.Diagnostics.ProcessStartInfo("git")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var arg in args(items[i])) info.ArgumentList.Add(arg);
        using var process = System.Diagnostics.Process.Start(info)!;
        using var stop = ct.Register(() =>
        {
            try { process.Kill(true); }
            catch (InvalidOperationException) { }
        });
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        await Task.WhenAll(stdout, stderr);
        ct.ThrowIfCancellationRequested();
        if (process.ExitCode != 0) throw new Exception($"Git exited with code {process.ExitCode}");
        output[i] = (await stdout).Trim();
    });
    return output;
}
