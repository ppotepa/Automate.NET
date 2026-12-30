using var input = File.OpenRead("upload");
var prefix = new byte[5];
var count = await input.ReadAtLeastAsync(prefix, prefix.Length, throwOnEndOfStream: false);
Console.WriteLine(count == prefix.Length && prefix.AsSpan().SequenceEqual("%PDF-"u8) ? "pdf" : "unknown");
