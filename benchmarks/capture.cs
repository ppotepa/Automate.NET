static async Task<string> Capture(string file, string args)
{
    var info = new System.Diagnostics.ProcessStartInfo(file, args)
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };
    using var process = System.Diagnostics.Process.Start(info)!;
    var output = process.StandardOutput.ReadToEndAsync();
    var error = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();
    await Task.WhenAll(output, error);
    if (process.ExitCode != 0) throw new Exception(await error);
    return (await output).Trim();
}
