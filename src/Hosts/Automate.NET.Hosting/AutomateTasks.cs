namespace Automate.NET.Hosting;

public static class AutomateTasks
{
    /// <summary>
    /// Starts both factories once, left to right, then waits for both tasks before
    /// returning their results or propagating the exception from awaiting the
    /// non-generic Task.WhenAll. The returned task does not aggregate both errors.
    /// Each factory controls its own cancellation.
    /// </summary>
    public static async Task<(TFirst First, TSecond Second)> BothAsync<TFirst, TSecond>(
        Func<Task<TFirst>> first, Func<Task<TSecond>> second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        Task<TFirst> left = Start(first);
        Task<TSecond> right = Start(second);
        await Task.WhenAll(left, right).ConfigureAwait(false);
        return (await left.ConfigureAwait(false), await right.ConfigureAwait(false));
    }

    // Synchronous exceptions must not prevent the other factory from starting or being awaited.
    private static Task<T> Start<T>(Func<Task<T>> factory)
    {
        try
        {
            return factory() ?? throw new InvalidOperationException("The factory returned a null task.");
        }
        catch (OperationCanceledException error)
        {
            var canceled = new TaskCompletionSource<T>();
            canceled.SetCanceled(error.CancellationToken);
            return canceled.Task;
        }
        catch (Exception error)
        {
            return Task.FromException<T>(error);
        }
    }
}
