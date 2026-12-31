using Automate.NET.Core;
using Automate.NET.Runtime;
using Automate.NET.Standard.Process;
using Microsoft.Extensions.DependencyInjection;

namespace Automate.NET.Hosting;

/// <summary>Runs a foreground process without a shell. Arguments are passed individually.</summary>
public static class AutomateProcess
{
    private static readonly Lazy<VerbImplementationDescriptor> DefaultOperation = new(() =>
        Resolve(new LanguageCompiler().Compile(modules: [new ProcessModule()])));

    /// <summary>Returns trimmed stdout on success. A nonzero exit raises AUTO-PROC-004.</summary>
    public static Task<string> CaptureAsync(string fileName, params string[] arguments) =>
        CaptureAsync(fileName, CancellationToken.None, arguments);

    public static Task<string> CaptureAsync(string fileName, CancellationToken cancellationToken, params string[] arguments) =>
        ExecuteAsync(fileName, arguments, Capture, cancellationToken);

    /// <summary>Captures stdout using the host's registered process module, policies and observer.</summary>
    public static Task<string> CaptureAsync(IServiceProvider services, ProcessSpec spec, CancellationToken cancellationToken = default) =>
        ExecuteAsync(services, spec, Capture, cancellationToken);

    /// <summary>Returns the exit code and untrimmed streams, including for nonzero exits.</summary>
    public static Task<ProcessResult> RunAsync(string fileName, params string[] arguments) =>
        RunAsync(fileName, CancellationToken.None, arguments);

    public static Task<ProcessResult> RunAsync(string fileName, CancellationToken cancellationToken, params string[] arguments) =>
        ExecuteAsync(fileName, arguments, static (_, result) => result, cancellationToken);

    /// <summary>Uses the host's policies and observer. A nonzero exit is a completed invocation.</summary>
    public static Task<ProcessResult> RunAsync(IServiceProvider services, ProcessSpec spec, CancellationToken cancellationToken = default) =>
        ExecuteAsync(services, spec, static (_, result) => result, cancellationToken);

    private static async Task<TResult> ExecuteAsync<TResult>(string fileName, string[] arguments,
        Func<ProcessSpec, ProcessResult, TResult> project, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(arguments);
        var spec = new ProcessSpec(fileName, ArgumentList: arguments);
        using var executor = new OperationExecutor(new AllowAllCapabilityPolicy(), new ExecutionPolicy());
        return await ExecuteAsync(executor, DefaultOperation.Value, spec, project, cancellationToken).ConfigureAwait(false);
    }

    private static Task<TResult> ExecuteAsync<TResult>(IServiceProvider services, ProcessSpec spec,
        Func<ProcessSpec, ProcessResult, TResult> project, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(spec);
        cancellationToken.ThrowIfCancellationRequested();
        return ExecuteAsync(services.GetRequiredService<OperationExecutor>(),
            Resolve(services.GetRequiredService<LanguageSnapshot>()), spec, project, cancellationToken);
    }

    private static VerbImplementationDescriptor Resolve(LanguageSnapshot snapshot) =>
        snapshot.Verbs.SelectMany(verb => verb.Implementations)
            .SingleOrDefault(operation => operation.ImplementationType == typeof(RunProcess))
        ?? throw new InvalidOperationException("The standard process module is not registered.");

    private static Task<TResult> ExecuteAsync<TResult>(OperationExecutor executor, VerbImplementationDescriptor operation,
        ProcessSpec spec, Func<ProcessSpec, ProcessResult, TResult> project, CancellationToken cancellationToken)
    {
        if (spec.FileName.Contains('\0'))
            throw new ArgumentException("A process file name cannot contain NUL.", "fileName");
        bool invalid = spec.ArgumentList is { Count: > 0 } args
            ? args.Any(arg => arg is null || arg.Contains('\0'))
            : spec.Arguments?.Contains('\0') == true;
        if (invalid)
            throw new ArgumentException("Process arguments cannot be null or contain NUL.", "arguments");

        return executor.ExecuteAsync(operation, operation.Constructors.Single(), [spec, Array.Empty<string>()],
            result => project(spec, (ProcessResult)result!), cancellationToken).AsTask();
    }

    private static string Capture(ProcessSpec spec, ProcessResult result)
    {
        // Keep this check inside the observed stage. Streams and arguments may contain credentials.
        if (!result.IsOk)
            throw new ExecutionFailureException("AUTO-PROC-004", $"Process '{spec.FileName}' exited with code {result.ExitCode}.");
        return result.StdOut.Trim();
    }
}
