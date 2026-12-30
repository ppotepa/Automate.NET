using System.Text.Json;
using Automate.NET.Git;

Console.WriteLine(JsonSerializer.Serialize(await GitRepository.SnapshotAsync()));
