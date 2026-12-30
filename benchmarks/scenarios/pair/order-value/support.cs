readonly record struct Product(string Name, int Price);

sealed class Inventory : HttpMessageHandler
{
    private readonly TaskCompletionSource _both = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _started;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        var path = request.RequestUri?.AbsolutePath;
        var body = (Interlocked.Increment(ref _started), path) switch
        {
            (1, "/products/42;rev=2") => """{"name":"Binder","price":3}""",
            (2, "/orders/42") => "4",
            _ => throw new InvalidOperationException("Requests must start exactly once, in declaration order.")
        };
        if (path == "/orders/42")
            _both.SetResult();
        await _both.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        return new HttpResponseMessage { Content = new StringContent(body) };
    }
}
