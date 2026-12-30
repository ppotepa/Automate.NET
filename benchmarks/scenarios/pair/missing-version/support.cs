sealed class Mirror : HttpMessageHandler
{
    public bool ChecksumRead { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (request.RequestUri?.AbsolutePath == "/version")
            return new HttpResponseMessage(System.Net.HttpStatusCode.NotFound);
        if (request.RequestUri?.AbsolutePath != "/checksum")
            throw new InvalidOperationException();
        await Task.Yield();
        ChecksumRead = true;
        return new HttpResponseMessage { Content = new StringContent("3dc9") };
    }
}
