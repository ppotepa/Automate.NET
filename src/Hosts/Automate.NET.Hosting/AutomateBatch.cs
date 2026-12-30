namespace Automate.NET.Hosting;

/// <summary>Bounded asynchronous operations over a finite sequence.</summary>
public static class AutomateBatch
{
    /// <summary>
    /// Enumerates once, starts at most <paramref name="limit"/> operations at a time,
    /// and returns results in input order. Failure or cancellation signals the worker
    /// tokens and waits for started operations to finish before propagating the error.
    /// </summary>
    public static async Task<TResult[]> MapAsync<T, TResult>(IEnumerable<T> items, int limit,
        Func<T, CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        ArgumentNullException.ThrowIfNull(operation);
        cancellationToken.ThrowIfCancellationRequested();

        Task<TResult> Start(T item, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return operation(item, token) ?? throw new InvalidOperationException("The operation returned a null task.");
        }

        var options = new ParallelOptions { MaxDegreeOfParallelism = limit, CancellationToken = cancellationToken };
        if (items is T[] array)
        {
            // Arrays already have stable indices. Each worker owns a distinct result slot.
            var output = new TResult[array.Length];
            await Parallel.ForAsync(0, array.Length, options, async (i, token) =>
                output[i] = await Start(array[i], token).ConfigureAwait(false)).ConfigureAwait(false);
            return output;
        }

        var results = new List<TResult>();
        var indexed = items.Select(static (item, index) => (item, index));
        await Parallel.ForEachAsync(indexed, options, async (entry, token) =>
        {
            TResult value = await Start(entry.item, token).ConfigureAwait(false);

            // A later item can finish before an earlier one. Only successful runs return this list.
            lock (results)
            {
                while (results.Count <= entry.index)
                    results.Add(default!);
                results[entry.index] = value;
            }
        }).ConfigureAwait(false);
        return results.ToArray();
    }
}
