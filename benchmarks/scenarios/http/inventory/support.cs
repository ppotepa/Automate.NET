readonly record struct Product(string Name, int Quantity);

sealed class Warehouse : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (request.Method != HttpMethod.Get || request.RequestUri?.AbsolutePath != "/stock/32")
            throw new InvalidOperationException();
        return Task.FromResult(new HttpResponseMessage
        {
            Content = new StringContent("""{"name":"Pens","quantity":"42"}""")
        });
    }
}
