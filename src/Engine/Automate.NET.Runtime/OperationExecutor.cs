using Automate.NET.Core;
using System.Collections;
using System.Diagnostics;

namespace Automate.NET.Runtime;

/// <summary>Executes one resolved operation with the same policies as a script stage.</summary>
public sealed class OperationExecutor : IDisposable
{
    private readonly ICapabilityPolicy _capabilities;
    private readonly ExecutionPolicy _policy;
    private readonly IExecutionObserver _observer;
    private readonly IServiceProvider? _services;
    private readonly SemaphoreSlim _observerGate = new(1, 1);

    public OperationExecutor(ICapabilityPolicy capabilities, ExecutionPolicy policy,
        IExecutionObserver? observer = null, IServiceProvider? services = null)
    {
        _capabilities = capabilities;
        _policy = policy;
        _observer = observer ?? NullExecutionObserver.Instance;
        _services = services;
    }

    /// <summary>
    /// Invokes a registered implementation with its constructor arguments. The projection is part
    /// of the observed stage, so an unsuccessful result can be reported as a failure by the caller.
    /// </summary>
    public async ValueTask<TResult> ExecuteAsync<TResult>(VerbImplementationDescriptor operation,
        ConstructorDescriptor constructor, object?[] arguments, Func<object?, TResult> project,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(project);
        ValidateCapabilities(operation);
        if (!operation.Constructors.Contains(constructor))
            throw new ArgumentException("Expected a constructor for this operation.", nameof(constructor));
        if (arguments.Length != constructor.Parameters.Count)
            throw new ArgumentException("Expected one argument per constructor parameter.", nameof(arguments));

        object?[] args = arguments.ToArray();
        var run = new ExecutionRun();
        await PublishAsync(new(run.NextSequence(), ExecutionEventKind.RunStarted)).ConfigureAwait(false);
        try
        {
            TResult result = await ExecuteStageAsync(run, operation, constructor, args, new RuntimeState(),
                project, cancellationToken).ConfigureAwait(false);
            await PublishAsync(new(run.NextSequence(), ExecutionEventKind.RunCompleted, Success: true)).ConfigureAwait(false);
            return result;
        }
        catch (Exception ex)
        {
            await PublishAsync(new(run.NextSequence(), ExecutionEventKind.RunCompleted, Success: false, Error: ex.Message)).ConfigureAwait(false);
            throw;
        }
    }

    internal void ValidateCapabilities(VerbImplementationDescriptor operation)
    {
        foreach (string capability in operation.Capabilities)
            if (!_capabilities.IsAllowed(capability))
                throw new UnauthorizedAccessException($"Capability '{capability}' is required by {operation.Name}.");
    }

    internal async ValueTask<TResult> ExecuteStageAsync<TResult>(ExecutionRun run, VerbImplementationDescriptor operation,
        ConstructorDescriptor constructor, object?[] args, RuntimeState state, Func<object?, TResult> project, CancellationToken ct)
    {
        ValidateScopedCapabilities(operation, constructor, args);
        int attempts = _policy.AttemptsFor(operation.Traits);
        int used = 0;
        DateTimeOffset started = DateTimeOffset.UtcNow;
        var timer = Stopwatch.StartNew();
        await PublishAsync(new(run.NextSequence(), ExecutionEventKind.StageStarted, Verb: operation.Name,
            Implementation: operation.ImplementationType.FullName)).ConfigureAwait(false);

        Exception? failure = null;
        try
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                used++;
                using CancellationTokenSource? timeout = CreateTimeout(ct, _policy.TimeoutFor(operation.Traits));
                try
                {
                    object? result = await InvokeAttemptAsync(operation, constructor, args, state, timeout?.Token ?? ct).ConfigureAwait(false);
                    return project(result);
                }
                catch (OperationCanceledException) when (timeout is { IsCancellationRequested: true } && !ct.IsCancellationRequested)
                {
                    throw new ExecutionFailureException("AUTO-RUN-021", $"Stage '{operation.Name}' exceeded its execution timeout.");
                }
                catch (Exception ex) when (used < attempts && ex is not OperationCanceledException && ex is not UnauthorizedAccessException)
                {
                    if (_policy.RetryDelay > TimeSpan.Zero)
                        await Task.Delay(_policy.RetryDelay, ct).ConfigureAwait(false);
                }
            }
        }
        catch (Exception ex)
        {
            failure = ex;
            throw;
        }
        finally
        {
            timer.Stop();
            run.AddTrace(new(run.NextSequence(), "sentence", operation.Name, operation.ImplementationType.FullName,
                started, timer.Elapsed, failure is null, used, operation.ResultType.FullName, operation.Capabilities, operation.Traits, failure?.Message));
            await PublishAsync(new(run.NextSequence(), ExecutionEventKind.StageCompleted, Verb: operation.Name,
                Implementation: operation.ImplementationType.FullName, Success: failure is null, Attempts: used,
                Duration: timer.Elapsed, Detail: operation.Name, Error: failure?.Message)).ConfigureAwait(false);
        }
    }

    internal async ValueTask PublishAsync(ExecutionEvent item)
    {
        await _observerGate.WaitAsync().ConfigureAwait(false);
        try
        {
            await _observer.OnEventAsync(item).ConfigureAwait(false);
        }
        catch { }
        finally { _observerGate.Release(); }
    }

    private async ValueTask<object?> InvokeAttemptAsync(VerbImplementationDescriptor operation, ConstructorDescriptor constructor, object?[] args, RuntimeState state, CancellationToken token)
    {
        IExecutionTransaction? transaction = null;
        if (operation.Traits.Contains(ExecutionTrait.Transactional))
        {
            ITransactionCoordinator? coordinator = _services?.GetService(typeof(ITransactionCoordinator)) as ITransactionCoordinator;
            if (coordinator is null && _policy.RequireTransactionCoordinatorForTransactional)
                throw new InvalidOperationException($"Transactional implementation '{operation.ImplementationType.FullName}' requires ITransactionCoordinator.");
            if (coordinator is not null)
                transaction = await coordinator.BeginAsync(operation.StableId, token).ConfigureAwait(false);
        }
        try
        {
            object verb = constructor.Activator(args);
            var context = new VerbExecutionContext(_services, state.Variables, state.PipelineValue, transaction);
            object? result = await operation.Invoker(verb, context, token).ConfigureAwait(false);
            if (transaction is not null)
                await transaction.CommitAsync(token).ConfigureAwait(false);
            return result;
        }
        catch
        {
            if (transaction is not null)
            {
                try
                {
                    await transaction.RollbackAsync(token).ConfigureAwait(false);
                }
                catch { }
            }
            throw;
        }
        finally
        {
            if (transaction is not null)
                await transaction.DisposeAsync().ConfigureAwait(false);
        }
    }

    private void ValidateScopedCapabilities(VerbImplementationDescriptor operation, ConstructorDescriptor constructor, object?[] args)
    {
        if (_capabilities is not IScopedCapabilityPolicy scoped)
            return;
        foreach (string capability in operation.Capabilities)
        {
            if (scoped.IsAllowed(capability, null))
                continue;
            bool allowed = constructor.Parameters.Where(parameter => !parameter.IsService).Select(parameter => args[parameter.Position]).Any(resource => ResourceAllowed(scoped, capability, resource));
            if (!allowed)
                throw new UnauthorizedAccessException($"Capability '{capability}' is not allowed for resources used by {operation.Name}.");
        }
    }

    private static bool ResourceAllowed(IScopedCapabilityPolicy scoped, string capability, object? resource)
    {
        if (resource is null)
            return false;
        if (scoped.IsAllowed(capability, resource))
            return true;
        if (resource is string or byte[] or ReadOnlyMemory<byte>)
            return false;
        if (resource is IEnumerable enumerable)
            foreach (object? item in enumerable)
                if (ResourceAllowed(scoped, capability, item))
                    return true;
        return false;
    }

    private static CancellationTokenSource? CreateTimeout(CancellationToken parent, TimeSpan? duration)
    {
        if (duration is null || duration <= TimeSpan.Zero)
            return null;
        var cts = CancellationTokenSource.CreateLinkedTokenSource(parent);
        cts.CancelAfter(duration.Value);
        return cts;
    }

    public void Dispose() => _observerGate.Dispose();
}

internal sealed class ExecutionRun
{
    private readonly List<ExecutionTraceEntry> _trace = [];
    private int _sequence;

    public int NextSequence() => Interlocked.Increment(ref _sequence);

    public void AddTrace(ExecutionTraceEntry entry)
    {
        lock (_trace)
            _trace.Add(entry);
    }

    public ExecutionTraceEntry[] Snapshot()
    {
        lock (_trace)
            return _trace.OrderBy(x => x.Sequence).ToArray();
    }
}
