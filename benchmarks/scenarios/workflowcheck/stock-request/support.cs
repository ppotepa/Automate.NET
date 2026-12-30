readonly record struct Order(string Sku, int Target);
readonly record struct Stock(string Label, int Available);

sealed class Warehouse : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        string body = request.RequestUri?.AbsolutePath switch
        {
            "/R12" => """{"label":"Red ink","available":8}""",
            "/C07" => """{"label":"Cards","available":20}""",
            _ => throw new InvalidOperationException("Unknown SKU")
        };
        return Task.FromResult(new HttpResponseMessage { Content = new StringContent(body) });
    }
}
