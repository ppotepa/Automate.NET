using Automate.NET.Hosting;
using NUnit.Framework;
using System.Net;
using System.Text.Json;

namespace Automate.NET.Tests;

public sealed class AutomateJsonTests
{
    private sealed record Item(string Name, int Count);

    private DirectoryInfo _folder = null!;
    private string Document => Path.Combine(_folder.FullName, "sample file.json");

    [SetUp]
    public void CreateDirectory() => _folder = Directory.CreateTempSubdirectory("automate-json-");

    [TearDown]
    public void DeleteDirectory() => _folder.Delete(recursive: true);

    [Test]
    public async Task Round_trip_uses_file_JSON_defaults_and_replaces_the_whole_document()
    {
        var item = new Item("Łódź", 42);
        await AutomateJson.WriteAsync(Document, item);
        Assert.That(await File.ReadAllTextAsync(Document), Is.EqualTo(JsonSerializer.Serialize(item)));
        Assert.That(await AutomateJson.ReadAsync<Item>(Document), Is.EqualTo(item));

        await AutomateJson.WriteAsync(Document, 7);
        Assert.That(await AutomateJson.ReadAsync<int>(Document), Is.EqualTo(7));
        Assert.That(Directory.GetFiles(_folder.FullName), Is.EqualTo(new[] { Document }));
    }

    [TestCase("null")]
    [TestCase("{")]
    [TestCase("""{"Name":"x","Count":"7"}""")]
    public async Task Read_rejects_null_malformed_or_web_only_JSON(string text)
    {
        await File.WriteAllTextAsync(Document, text);
        Assert.CatchAsync<JsonException>(() => AutomateJson.ReadAsync<Item>(Document));
    }

    [Test]
    public void Missing_files_and_cancellation_remain_distinguishable()
    {
        Assert.ThrowsAsync<FileNotFoundException>(() => AutomateJson.ReadAsync<Item>(Document));
        var canceled = new CancellationToken(canceled: true);
        Assert.CatchAsync<OperationCanceledException>(() => AutomateJson.ReadAsync<Item>(Document, canceled));
        Assert.CatchAsync<OperationCanceledException>(() => AutomateJson.WriteAsync(Document, 42, canceled));
        Assert.That(Directory.GetFiles(_folder.FullName), Is.Empty);
    }

    [Test]
    public void Write_rejects_missing_names_and_null_values()
    {
        Assert.ThrowsAsync<ArgumentException>(() => AutomateJson.WriteAsync("", 1));
        Assert.ThrowsAsync<ArgumentException>(() => AutomateJson.WriteAsync(_folder.Root.FullName, 1));
        Assert.ThrowsAsync<ArgumentException>(() => AutomateJson.WriteAsync(_folder.FullName, 1));
        Assert.ThrowsAsync<ArgumentNullException>(() => AutomateJson.WriteAsync<string>(Document, null!));
        Assert.That(Directory.GetFiles(_folder.FullName), Is.Empty);
    }

    [Test]
    public async Task Failed_and_canceled_writes_preserve_existing_data_and_remove_staging_files()
    {
        await File.WriteAllTextAsync(Document, "1234");
        Assert.ThrowsAsync<NotSupportedException>(() => AutomateJson.WriteAsync(Document, typeof(Item)));
        using var cts = new CancellationTokenSource();
        IEnumerable<int> CancelWhileWriting()
        {
            yield return 7;
            cts.Cancel();
            yield return 8;
        }

        Assert.CatchAsync<OperationCanceledException>(() => AutomateJson.WriteAsync(Document, CancelWhileWriting(), cts.Token));
        Assert.That(await File.ReadAllTextAsync(Document), Is.EqualTo("1234"));
        Assert.That(Directory.GetFiles(_folder.FullName), Is.EqualTo(new[] { Document }));
    }

    [Test]
    public async Task Get_uses_web_defaults_and_leaves_the_callers_client_open()
    {
        using HttpClient client = Client((request, _) =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(request.RequestUri, Is.EqualTo(new Uri("https://example.invalid/api/item")));
            return Reply("""{"name":"demo","count":"7"}""");
        });
        Assert.That(await AutomateJson.GetAsync<Item>(client, "item"), Is.EqualTo(new Item("demo", 7)));
        Assert.That(await AutomateJson.GetAsync<Item>(client, "item"), Is.EqualTo(new Item("demo", 7)));
    }

    [TestCase("null")]
    [TestCase("[")]
    public void Get_rejects_null_and_malformed_JSON(string text)
    {
        using HttpClient client = Client((_, _) => Reply(text));
        Assert.CatchAsync<JsonException>(() => AutomateJson.GetAsync<Item>(client, "item"));
    }

    [Test]
    public void Get_reports_status_before_reading_error_body()
    {
        using HttpClient client = Client((_, _) => Reply("not JSON", HttpStatusCode.NotFound));
        var failure = Assert.ThrowsAsync<HttpRequestException>(() => AutomateJson.GetAsync<Item>(client, "item"));
        Assert.That(failure!.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public void Get_propagates_cancellation_to_the_handler()
    {
        using var cts = new CancellationTokenSource();
        using HttpClient client = Client((_, token) =>
        {
            cts.Cancel();
            token.ThrowIfCancellationRequested();
            return Reply("1");
        });
        Assert.CatchAsync<OperationCanceledException>(() => AutomateJson.GetAsync<int>(client, "item", cts.Token));
    }

    private static HttpClient Client(Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> send) =>
        new(new Handler(send))
        {
            BaseAddress = new Uri("https://example.invalid/api/")
        };

    private static HttpResponseMessage Reply(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status)
        {
            Content = new StringContent(body)
        };

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(send(request, cancellationToken));
    }
}
