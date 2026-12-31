using Automate.NET.Hosting;
using Automate.NET.Standard.Process;
using NUnit.Framework;

namespace Automate.NET.Tests;

public sealed class ProcessTimeoutRegressionTests
{
    [Test]
    public async Task Cancellation_interrupts_pipe_reads_after_the_direct_child_exits()
    {
        string fixture = Path.Combine(AppContext.BaseDirectory, "Automate.NET.ProcessFixture.dll");
        string marker = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        using var cancellation = new CancellationTokenSource();
        Task<string> capture = AutomateProcess.CaptureAsync("dotnet", cancellation.Token, fixture, "inherit-streams", marker);
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            while (!File.Exists(marker) && !capture.IsCompleted)
                await Task.Delay(10, deadline.Token);
            Assert.That(capture.IsCompleted, Is.False, "The descendant should still hold the inherited pipes.");

            cancellation.Cancel();
            Assert.CatchAsync<OperationCanceledException>(() => capture.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.That(File.Exists(marker), Is.True, "Cancellation should finish before the descendant closes its pipes.");
        }
        finally
        {
            cancellation.Cancel();
            File.Delete(marker);
        }
    }

    [Test]
    public void Unsupported_timer_duration_is_rejected_before_starting_the_process()
    {
        using var host = AutomateHost.Create();
        // Attempting to launch first would produce AUTO-PROC-002 for the missing executable.
        var spec = new ProcessSpec("automate-test-executable-that-does-not-exist", Timeout: TimeSpan.FromDays(60));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => AutomateProcess.CaptureAsync(host, spec));
    }
}
