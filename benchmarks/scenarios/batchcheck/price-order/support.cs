readonly record struct Quote(string Fruit, int Price);

sealed class Prices : HttpMessageHandler
{
    private readonly TaskCompletionSource _fig = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _active;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (Interlocked.Increment(ref _active) > 2)
            throw new InvalidOperationException("Request limit exceeded");
        try
        {
            string body;
            switch (request.RequestUri?.AbsolutePath)
            {
                case "/plum":
                    await _fig.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
                    body = """{"fruit":"plum","price":3}""";
                    break;
                case "/fig":
                    _fig.TrySetResult();
                    body = """{"fruit":"fig","price":5}""";
                    break;
                case "/pear":
                    body = """{"fruit":"pear","price":4}""";
                    break;
                case "/apple":
                    body = """{"fruit":"apple","price":2}""";
                    break;
                default:
                    throw new InvalidOperationException("Unknown quote");
            }
            return new HttpResponseMessage { Content = new StringContent(body) };
        }
        finally
        {
            Interlocked.Decrement(ref _active);
        }
    }
}
