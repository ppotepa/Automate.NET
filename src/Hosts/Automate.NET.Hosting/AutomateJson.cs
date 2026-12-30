using Automate.NET.Core;
using System.Net.Http.Json;
using System.Text.Json;

namespace Automate.NET.Hosting;

/// <summary>Typed JSON operations for trusted .NET programs. Reads require a non-null result.</summary>
public static class AutomateJson
{
    /// <summary>Reads a UTF-8 JSON file using the default System.Text.Json options.</summary>
    public static async Task<T> ReadAsync<T>(string path, CancellationToken cancellationToken = default) where T : notnull
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
            4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return await JsonSerializer.DeserializeAsync<T>(input, cancellationToken: cancellationToken).ConfigureAwait(false)
            ?? throw new JsonException("Expected a non-null JSON value.");
    }

    /// <summary>Writes a complete UTF-8 document into an existing directory before replacing the destination.</summary>
    public static async Task WriteAsync<T>(string path, T value, CancellationToken cancellationToken = default) where T : notnull
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(value);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string destination = Path.GetFullPath(path);
        string? directory = Path.GetDirectoryName(destination);
        if (directory is null || Path.EndsInDirectorySeparator(destination) || Directory.Exists(destination))
            throw new ArgumentException("Expected a file path.", nameof(path));
        string temporary = Path.Combine(directory, Path.GetRandomFileName());
        var options = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous
        };
        if (!OperatingSystem.IsWindows())
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        // Only clean up a file we created. Publish under the same lock as script writers.
        var output = new FileStream(temporary, options);
        try
        {
            await using (output.ConfigureAwait(false))
                await JsonSerializer.SerializeAsync(output, value, cancellationToken: cancellationToken).ConfigureAwait(false);

            using IDisposable lease = await FileWriteLock.AcquireAsync(destination, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, destination, overwrite: true);
        }
        catch
        {
            try
            {
                File.Delete(temporary);
            }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            {
                // Preserve the original serialization, cancellation or publication error.
            }
            throw;
        }
    }

    /// <summary>Gets typed JSON with web defaults and the caller's HTTP client. Non-success status codes throw.</summary>
    public static async Task<T> GetAsync<T>(HttpClient client, string uri, CancellationToken cancellationToken = default) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(uri);
        cancellationToken.ThrowIfCancellationRequested();
        return await client.GetFromJsonAsync<T>(uri, cancellationToken).ConfigureAwait(false)
            ?? throw new JsonException("Expected a non-null JSON value.");
    }
}
