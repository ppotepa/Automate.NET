using Automate.NET.Core;
using Automate.NET.Runtime;
using Automate.NET.Standard.Process;
using Microsoft.Extensions.DependencyInjection;

namespace Automate.NET.Hosting;

/// <summary>Runs a foreground process without a shell and returns trimmed stdout on success.</summary>
public static class AutomateProcess
{
    private static readonly Lazy<VerbImplementationDescriptor> DefaultOperation = new(() =>
        Resolve(new LanguageCompiler().Compile(modules: [new ProcessModule()])));

    /// <summary>Runs a trusted command with default execution settings. Each argument is passed separately.</summary>
    public static Task<string> CaptureAsync(string fileName, params string[] arguments) =>
        CaptureAsync(fileName, CancellationToken.None, arguments);

    public static async Task<string> CaptureAsync(string fileName, CancellationToken cancellationToken, params string[] arguments)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(arguments);
        foreach (string argument in arguments)
        {
            if (argument is null || argument.Contains('\0'))
                throw new ArgumentException("Process arguments cannot be null or contain NUL.", nameof(arguments));
        }
        var spec = new ProcessSpec(fileName, ArgumentList: arguments);
        using var executor = new OperationExecutor(new AllowAllCapabilityPolicy(), new ExecutionPolicy());
        return await CaptureAsync(executor, DefaultOperation.Value, spec, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Runs using the supplied Automate host's registered process module, policies and observer.</summary>
    public static Task<string> CaptureAsync(IServiceProvider services, ProcessSpec spec, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(spec);
        cancellationToken.ThrowIfCancellationRequested();
        return CaptureAsync(services.GetRequiredService<OperationExecutor>(),
            Resolve(services.GetRequiredService<LanguageSnapshot>()), spec, cancellationToken);
    }

    private static VerbImplementationDescriptor Resolve(LanguageSnapshot snapshot) =>
        snapshot.Verbs.SelectMany(verb => verb.Implementations)
            .SingleOrDefault(operation => operation.ImplementationType == typeof(RunProcess))
        ?? throw new InvalidOperationException("The standard process module is not registered.");

    private static Task<string> CaptureAsync(OperationExecutor executor, VerbImplementationDescriptor operation,
        ProcessSpec spec, CancellationToken cancellationToken) =>
        executor.ExecuteAsync(operation, operation.Constructors.Single(), [spec, Array.Empty<string>()], result =>
        {
            var process = (ProcessResult)result!;
            // Standard error can contain credentials. Keep command arguments and streams out of diagnostics.
            if (!process.IsOk)
                throw new ExecutionFailureException("AUTO-PROC-004", $"Process '{spec.FileName}' exited with code {process.ExitCode}.");
            return process.StdOut.Trim();
        }, cancellationToken).AsTask();
}
