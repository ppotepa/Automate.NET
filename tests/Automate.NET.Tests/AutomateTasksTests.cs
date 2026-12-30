using Automate.NET.Hosting;
using NUnit.Framework;

namespace Automate.NET.Tests;

public sealed class AutomateTasksTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

    [Test]
    public async Task Starts_in_order_and_pairs_mixed_results_even_if_second_finishes_first()
    {
        var order = new List<string>();
        var first = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var second = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pair = AutomateTasks.BothAsync(() =>
        {
            order.Add("first");
            return first.Task;
        }, () =>
        {
            order.Add("second");
            return second.Task;
        });

        Assert.That(order, Is.EqualTo(new[] { "first", "second" }));
        second.SetResult("two");
        Assert.That(pair.IsCompleted, Is.False);
        first.SetResult(1);
        var result = await pair.WaitAsync(Limit);
        Assert.That(result.First, Is.EqualTo(1));
        Assert.That(result.Second, Is.EqualTo("two"));
        Assert.That(order, Has.Count.EqualTo(2));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Synchronous_failure_waits_for_the_other_task(bool failFirst)
    {
        var sibling = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var failure = new FormatException("bad input");
        Func<Task<int>> fail = () => throw failure;
        Func<Task<int>> wait = () => sibling.Task;
        var pair = failFirst ? AutomateTasks.BothAsync(fail, wait) : AutomateTasks.BothAsync(wait, fail);
        Assert.That(pair.IsCompleted, Is.False);

        sibling.SetResult(42);
        Assert.That(Assert.ThrowsAsync<FormatException>(() => pair.WaitAsync(Limit)), Is.SameAs(failure));
    }

    [Test]
    public void Asynchronous_failure_takes_precedence_over_synchronous_cancellation()
    {
        var sibling = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pair = AutomateTasks.BothAsync<int, long>(() => throw new OperationCanceledException(), () => sibling.Task);
        Assert.That(pair.IsCompleted, Is.False);

        var failure = new IOException("missing file");
        sibling.SetException(failure);
        Assert.That(Assert.ThrowsAsync<IOException>(() => pair.WaitAsync(Limit)), Is.SameAs(failure));
        Assert.That(pair.IsFaulted, Is.True);
    }

    [Test]
    public void Both_faults_follow_the_same_precedence_as_WhenAll()
    {
        Task<int> first = Task.FromException<int>(new IOException());
        Task<string> second = Task.FromException<string>(new FormatException());
        var expected = Assert.CatchAsync(() => Task.WhenAll(first, second).WaitAsync(Limit));
        var pair = AutomateTasks.BothAsync(() => first, () => second);
        Assert.That(Assert.CatchAsync(() => pair.WaitAsync(Limit)), Is.SameAs(expected));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Same_result_types_use_non_generic_WhenAll_even_when_faults_arrive_in_reverse(bool reverse)
    {
        var first = new TaskCompletionSource<int>();
        var second = new TaskCompletionSource<int>();
        var all = Task.WhenAll((Task)first.Task, second.Task);
        var pair = AutomateTasks.BothAsync(() => first.Task, () => second.Task);
        (reverse ? second : first).SetException(new FormatException());
        Assert.That(pair.IsCompleted, Is.False);
        (reverse ? first : second).SetException(new IOException());
        var expected = Assert.CatchAsync(() => all.WaitAsync(Limit));
        Assert.That(Assert.CatchAsync(() => pair.WaitAsync(Limit)), Is.SameAs(expected));
        Assert.That(pair.Exception!.InnerExceptions, Has.Count.EqualTo(1));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Cancellation_waits_for_the_other_branch_and_preserves_the_token(bool synchronous)
    {
        var token = new CancellationToken(canceled: true);
        var sibling = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pair = AutomateTasks.BothAsync(() => sibling.Task,
            () => synchronous ? throw new OperationCanceledException(token) : Task.FromCanceled<string>(token));
        Assert.That(pair.IsCompleted, Is.False);

        sibling.SetResult(7);
        var error = Assert.CatchAsync<OperationCanceledException>(() => pair.WaitAsync(Limit));
        Assert.That(error!.CancellationToken, Is.EqualTo(token));
        Assert.That(pair.IsCanceled, Is.True);
    }

    [Test]
    public void Validates_both_factories_before_starting_either()
    {
        int calls = 0;
        Task<int> Start() => Task.FromResult(++calls);
        Assert.ThrowsAsync<ArgumentNullException>(() => AutomateTasks.BothAsync<int, int>(Start, null!));
        Assert.ThrowsAsync<ArgumentNullException>(() => AutomateTasks.BothAsync<int, int>(null!, Start));
        Assert.That(calls, Is.Zero);
    }

    [Test]
    public void A_null_task_does_not_detach_the_other_branch()
    {
        var sibling = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pair = AutomateTasks.BothAsync<int, int>(() => null!, () => sibling.Task);
        Assert.That(pair.IsCompleted, Is.False);
        sibling.SetResult(42);
        Assert.ThrowsAsync<InvalidOperationException>(() => pair.WaitAsync(Limit));
    }
}
