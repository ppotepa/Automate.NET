static async Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(string file, params string[] args)
{
    var info = new System.Diagnostics.ProcessStartInfo(file)
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };
    foreach (var arg in args) info.ArgumentList.Add(arg);
    using var process = System.Diagnostics.Process.Start(info)!;
    var output = process.StandardOutput.ReadToEndAsync();
    var error = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();
    return (process.ExitCode, await output, await error);
}
