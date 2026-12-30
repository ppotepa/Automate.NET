sealed class StatusApi : HttpMessageHandler
{
    private readonly TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        // With two slots the third request can start only after the second finishes.
        var route = request.RequestUri!.AbsolutePath;
        if (route == "/archive")
            await release.Task.WaitAsync(TimeSpan.FromSeconds(10), token);
        if (route == "/inventory")
            release.TrySetResult();

        var state = route switch
        {
            "/archive" => "offline",
            "/pricing" => "ready",
            "/inventory" => "refreshing",
            "/orders" => "ready",
            _ => throw new InvalidOperationException(route)
        };
        return new HttpResponseMessage { Content = new StringContent(state) };
    }
}
