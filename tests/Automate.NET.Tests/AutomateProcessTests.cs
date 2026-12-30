using Automate.NET.Core;
using Automate.NET.Hosting;
using Automate.NET.Runtime;
using Automate.NET.Standard.Process;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using System.Text.Json;

namespace Automate.NET.Tests;

public sealed class AutomateProcessTests
{
    private static readonly string Fixture = Path.Combine(AppContext.BaseDirectory, "Automate.NET.ProcessFixture.dll");
    private static ProcessSpec Command(params string[] args) => new("dotnet", ArgumentList: [Fixture, .. args]);

    [Test]
    public async Task Capture_keeps_argv_boundaries_and_returns_only_trimmed_stdout()
    {
        string[] args = ["a b", "", "x\"y", "--flag", "a;b", "&&", "$HOME", "ąę"];
        string json = await AutomateProcess.CaptureAsync("dotnet", [Fixture, "arguments", .. args]);
        Assert.That(JsonSerializer.Deserialize<string[]>(json), Is.EqualTo(args));
        Assert.That(await AutomateProcess.CaptureAsync("dotnet", Fixture, "streams"), Is.EqualTo("fixture stdout"));
    }

    [Test]
    public void Invalid_arguments_are_rejected_before_launch_without_exposing_values()
    {
        foreach (string value in new[] { null!, "private\0suffix" })
        {
            var error = Assert.ThrowsAsync<ArgumentException>(() =>
                AutomateProcess.CaptureAsync("automate-test-executable-that-does-not-exist", value));
            Assert.That(error!.ParamName, Is.EqualTo("arguments"));
            Assert.That(error.Message, Does.Not.Contain("private"));
        }
    }

    [Test]
    public async Task Capture_checks_exit_status_without_changing_script_RUN()
    {
        using ServiceProvider host = AutomateHost.Create();
        var state = new RuntimeState();
        ProcessSpec spec = Command("exit", "42");
        state.SetVariable("spec", spec);
        RuntimeResult result = await host.GetRequiredService<AutomateEngine>().RunAsync("RUN [spec].", state);
        Assert.That(result.Success, Is.True);
        Assert.That(((ProcessResult)result.Result!).ExitCode, Is.EqualTo(42));

        var ex = Assert.ThrowsAsync<ExecutionFailureException>(() => AutomateProcess.CaptureAsync(host, spec));
        Assert.That(ex!.Code, Is.EqualTo("AUTO-PROC-004"));
        Assert.That(ex.Message, Does.Contain("42"));
    }

    [Test]
    public void Capture_reports_missing_executable_and_cancellation_separately()
    {
        const string missing = "automate-test-executable-that-does-not-exist";
        var ex = Assert.ThrowsAsync<ExecutionFailureException>(() => AutomateProcess.CaptureAsync(missing));
        Assert.That(ex!.Code, Is.EqualTo("AUTO-PROC-002"));
        Assert.CatchAsync<OperationCanceledException>(() => AutomateProcess.CaptureAsync(missing, new CancellationToken(true)));
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        Assert.CatchAsync<OperationCanceledException>(() => AutomateProcess.CaptureAsync("dotnet", cts.Token, Fixture, "sleep", "5000"));
    }

    [Test]
    public async Task Host_honors_capabilities_and_observes_only_authorized_commands()
    {
        var observer = new Observer();
        var scopes = new ScopedCapabilitySetPolicy()
            .Allow(StandardCapabilities.ProcessExecute, resource => resource is ProcessSpec { FileName: "dotnet" });
        using ServiceProvider host = AutomateHost.Create(new AutomateOptions { CapabilityPolicy = scopes, ExecutionObserver = observer });
        Assert.ThrowsAsync<UnauthorizedAccessException>(() => AutomateProcess.CaptureAsync(host, new ProcessSpec("forbidden")));
        Assert.That(observer.Events.Any(e => e.Kind == ExecutionEventKind.StageStarted), Is.False);
        observer.Events.Clear();

        Assert.That(await AutomateProcess.CaptureAsync(host, Command("streams")), Is.EqualTo("fixture stdout"));
        Assert.That(observer.Events.Select(e => e.Kind), Is.EqualTo(new[]
        {
            ExecutionEventKind.RunStarted, ExecutionEventKind.StageStarted,
            ExecutionEventKind.StageCompleted, ExecutionEventKind.RunCompleted
        }));
        Assert.That(observer.Events[2].Success, Is.True);
        Assert.That(observer.Events[2].Implementation, Is.EqualTo(typeof(RunProcess).FullName));
    }

    [Test]
    public void Host_honors_global_denial()
    {
        using ServiceProvider host = AutomateHost.Create(new AutomateOptions { AllowedCapabilities = new HashSet<string>() });
        Assert.ThrowsAsync<UnauthorizedAccessException>(() => AutomateProcess.CaptureAsync(host, Command("streams")));
    }

    [Test]
    public void Capture_records_nonzero_exit_as_failure_without_leaking_arguments_or_retrying()
    {
        var observer = new Observer();
        using ServiceProvider host = AutomateHost.Create(new AutomateOptions { ExecutionObserver = observer });
        var ex = Assert.ThrowsAsync<ExecutionFailureException>(() => AutomateProcess.CaptureAsync(host, Command("exit", "23", "private-argument")));
        Assert.That(ex!.Message, Does.Not.Contain("private-argument"));
        var stage = observer.Events.Single(e => e.Kind == ExecutionEventKind.StageCompleted);
        Assert.That(stage.Error, Is.EqualTo(ex.Message));
        Assert.That(stage.Attempts, Is.EqualTo(1));
        Assert.That(stage.Success, Is.False);
        Assert.That(observer.Events.Last().Success, Is.False);
    }

    [Test]
    public void Capture_uses_the_host_long_running_timeout()
    {
        using ServiceProvider host = AutomateHost.Create(new AutomateOptions
        {
            ConfigureExecution = policy => policy.LongRunningTimeout = TimeSpan.FromMilliseconds(80)
        });
        var ex = Assert.ThrowsAsync<ExecutionFailureException>(() => AutomateProcess.CaptureAsync(host, Command("sleep", "5000")));
        Assert.That(ex!.Code, Is.EqualTo("AUTO-RUN-021"));
    }

    private sealed class Observer : IExecutionObserver
    {
        public List<ExecutionEvent> Events { get; } = [];

        public ValueTask OnEventAsync(ExecutionEvent executionEvent, CancellationToken cancellationToken = default)
        {
            Events.Add(executionEvent);
            return ValueTask.CompletedTask;
        }
    }
}
