using System.Diagnostics;
using System.Text.Json;

string mode = args.FirstOrDefault() ?? "arguments";
switch (mode.ToLowerInvariant())
{
    case "arguments":
        Console.WriteLine(JsonSerializer.Serialize(args.Skip(1).ToArray()));
        return 0;
    case "streams":
        Console.WriteLine("fixture stdout");
        Console.Error.WriteLine("fixture stderr");
        return 0;
    case "inherit-streams":
        var start = new ProcessStartInfo("dotnet")
        {
            ArgumentList = { typeof(Program).Assembly.Location, "hold-streams", args[1], Environment.ProcessId.ToString() },
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true
        };
        using (Process.Start(start))
            return 0;
    case "hold-streams":
        try
        {
            using var parent = Process.GetProcessById(int.Parse(args[2]));
            if (!parent.WaitForExit(3000))
                return 1;
        }
        catch (ArgumentException) { } // The parent already exited.
        Console.Write("inherited stdout");
        Console.Error.Write("inherited stderr");
        // The test releases the pipes by deleting this marker. Bound the wait if the test fails.
        File.Open(args[1], FileMode.CreateNew, FileAccess.Write, FileShare.Delete).Dispose();
        var elapsed = Stopwatch.StartNew();
        while (File.Exists(args[1]) && elapsed.Elapsed < TimeSpan.FromSeconds(5))
            await Task.Delay(25);
        File.Delete(args[1]);
        return 0;
    case "exit":
        return args.Length > 1 && int.TryParse(args[1], out int exitCode) ? exitCode : 64;
    case "sleep":
        await Task.Delay(TimeSpan.FromMilliseconds(args.Length > 1 && int.TryParse(args[1], out int milliseconds) ? milliseconds : 1000));
        return 0;
    case "environment":
        Console.WriteLine(Environment.GetEnvironmentVariable(args.Length > 1 ? args[1] : "AUTOMATE_FIXTURE_VALUE") ?? "<missing>");
        return 0;
    case "working-directory":
        Console.WriteLine(Environment.CurrentDirectory);
        return 0;
    default:
        Console.Error.WriteLine($"Unknown fixture mode '{mode}'.");
        return 64;
}
