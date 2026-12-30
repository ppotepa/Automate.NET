sealed class CancelDownload(CancellationTokenSource stop) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        stop.Cancel();
        token.ThrowIfCancellationRequested();
        return Task.FromResult(new HttpResponseMessage { Content = new StringContent("512") });
    }
}
