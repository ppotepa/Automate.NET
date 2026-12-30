readonly record struct Release(string Version, string BuildUrl);
readonly record struct Build(string Status);

sealed class Deployments : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        string response = request.RequestUri?.AbsolutePath switch
        {
            "/latest" => """{"version":"2.3","buildUrl":"https://deploy.invalid/builds/7"}""",
            "/builds/7" => """{"status":"passed"}""",
            _ => throw new InvalidOperationException()
        };
        return Task.FromResult(new HttpResponseMessage { Content = new StringContent(response) });
    }
}
