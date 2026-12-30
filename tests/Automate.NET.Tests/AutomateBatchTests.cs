using Automate.NET.Hosting;
using NUnit.Framework;

namespace Automate.NET.Tests;

public sealed class AutomateBatchTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Test]
    public void Validates_before_enumerating_and_respects_pre_cancellation()
    {
        int enumerations = 0;
        IEnumerable<int> Source()
        {
            enumerations++;
            yield return 1;
        }

        static Task<int> Echo(int item, CancellationToken _) => Task.FromResult(item);
        Assert.ThrowsAsync<ArgumentNullException>(() => AutomateBatch.MapAsync<int, int>(null!, 1, Echo));
        Assert.ThrowsAsync<ArgumentNullException>(() => AutomateBatch.MapAsync<int, int>(Source(), 1, null!));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => AutomateBatch.MapAsync(Source(), 0, Echo));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => AutomateBatch.MapAsync(Source(), -1, Echo));
        Assert.CatchAsync<OperationCanceledException>(() =>
            AutomateBatch.MapAsync(Source(), 1, Echo, new CancellationToken(canceled: true)));
        Assert.That(enumerations, Is.Zero);
    }

    [Test]
    public async Task Empty_input_does_not_invoke_the_operation()
    {
        var result = await AutomateBatch.MapAsync<int, string>([], 2, (_, _) => throw new AssertionException("unexpected call"));
        Assert.That(result, Is.Empty);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Keeps_two_slots_busy_without_reading_ahead_and_returns_source_order(bool array)
    {
        var started = Enumerable.Range(0, 5).Select(_ => Signal()).ToArray();
        var release = started.Select(_ => Signal()).ToArray();
        int reads = 0, active = 0, passes = 0;
        IEnumerable<int> Source()
        {
            passes++;
            for (int i = 0; i < started.Length; i++)
            {
                Interlocked.Increment(ref reads);
                yield return i;
            }
        }

        IEnumerable<int> items = array ? Source().ToArray() : Source();
        var batch = AutomateBatch.MapAsync(items, 2, async (i, token) =>
        {
            Interlocked.Increment(ref active);
            started[i].SetResult();
            try
            {
                await release[i].Task.WaitAsync(Timeout, token);
                return $"item-{i}";
            }
            finally
            {
                Interlocked.Decrement(ref active);
            }
        });

        try
        {
            await started[0].Task.WaitAsync(Timeout);
            // The first operation stays blocked while the other slot processes all later items.
            for (int i = 1; i < started.Length; i++)
            {
                await started[i].Task.WaitAsync(Timeout);
                Assert.That(Volatile.Read(ref active), Is.EqualTo(2));
                if (!array)
                    Assert.That(Volatile.Read(ref reads), Is.EqualTo(i + 1));
                release[i].SetResult();
            }
            Assert.That(batch.IsCompleted, Is.False);
        }
        finally
        {
            foreach (var gate in release)
                gate.TrySetResult();
        }
        Assert.That(await batch.WaitAsync(Timeout), Is.EqualTo(new[] { "item-0", "item-1", "item-2", "item-3", "item-4" }));
        Assert.That(passes, Is.EqualTo(1));
        Assert.That(active, Is.Zero);
    }

    [TestCase(true, true)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(false, false)]
    public async Task Error_or_caller_cancellation_signals_and_drains_in_flight_work(bool cancel, bool array)
    {
        using var cts = new CancellationTokenSource();
        var entered = Signal();
        var stopping = Signal();
        var cleanup = Signal();
        var failure = new FormatException("bad row");
        int calls = 0;
        var items = Enumerable.Range(0, 10);
        var batch = AutomateBatch.MapAsync(array ? items.ToArray() : items, 2, async (i, token) =>
        {
            Interlocked.Increment(ref calls);
            if (i == 0)
            {
                await entered.Task.WaitAsync(Timeout);
                if (cancel)
                    cts.Cancel();
                else
                    throw failure;
                return 1;
            }

            using var registration = token.Register(() => stopping.TrySetResult());
            entered.TrySetResult();
            await cleanup.Task.WaitAsync(Timeout);
            return 2;
        }, cts.Token);

        try
        {
            await stopping.Task.WaitAsync(Timeout);
            Assert.That(batch.IsCompleted, Is.False);
        }
        finally
        {
            cleanup.TrySetResult();
        }
        if (cancel)
        {
            var error = Assert.CatchAsync<OperationCanceledException>(() => batch.WaitAsync(Timeout));
            Assert.That(error!.CancellationToken, Is.EqualTo(cts.Token));
        }
        else
            Assert.That(Assert.ThrowsAsync<FormatException>(() => batch.WaitAsync(Timeout)), Is.SameAs(failure));
        Assert.That(calls, Is.EqualTo(2));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Caller_cancellation_during_cleanup_can_supersede_a_worker_fault(bool array)
    {
        using var cts = new CancellationTokenSource();
        var sibling = Signal();
        var stopping = Signal();
        var release = Signal();
        var items = Enumerable.Range(0, 2);
        var batch = AutomateBatch.MapAsync(array ? items.ToArray() : items, 2, async (i, token) =>
        {
            if (i == 0)
            {
                await sibling.Task.WaitAsync(Timeout);
                throw new FormatException("bad row");
            }

            using var registration = token.Register(() => stopping.TrySetResult());
            sibling.TrySetResult();
            await release.Task.WaitAsync(Timeout);
            return 1;
        }, cts.Token);

        try
        {
            await stopping.Task.WaitAsync(Timeout);
            Assert.That(cts.IsCancellationRequested, Is.False);
            cts.Cancel();
            Assert.That(batch.IsCompleted, Is.False);
        }
        finally
        {
            release.TrySetResult();
        }
        var error = Assert.CatchAsync<OperationCanceledException>(() => batch.WaitAsync(Timeout));
        Assert.That(error!.CancellationToken, Is.EqualTo(cts.Token));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Disposes_the_enumerator_on_source_or_synchronous_operation_failure(bool sourceFails)
    {
        var failure = new IOException();
        bool disposed = false;
        IEnumerable<int> Source()
        {
            try
            {
                yield return 1;
                throw failure;
            }
            finally
            {
                disposed = true;
            }
        }

        var batch = AutomateBatch.MapAsync(Source(), 1, (i, _) => sourceFails ? Task.FromResult(i) : throw failure);
        Assert.That(Assert.ThrowsAsync<IOException>(() => batch.WaitAsync(Timeout)), Is.SameAs(failure));
        Assert.That(disposed, Is.True);
    }

    [Test]
    public void Rejects_null_tasks()
    {
        Assert.ThrowsAsync<InvalidOperationException>(() => AutomateBatch.MapAsync<int, int>([1], 1, (_, _) => null!).WaitAsync(Timeout));
    }
}
