record Release(string Version);

sealed class ReleaseServer : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.RequestUri?.AbsolutePath != "/latest.json" || !File.Exists("latest.json"))
            return new HttpResponseMessage(System.Net.HttpStatusCode.NotFound);
        var json = await File.ReadAllTextAsync("latest.json", ct);
        return new HttpResponseMessage { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
    }
}
