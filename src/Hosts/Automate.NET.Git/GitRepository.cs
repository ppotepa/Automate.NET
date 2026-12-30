using Automate.NET.Hosting;
using System.Globalization;

namespace Automate.NET.Git;

/// <summary>
/// A snapshot of the locally visible history reachable from one commit.
/// Branch is null for a detached HEAD. FirstDay is the earliest root author date,
/// and LastDay is the tip's author date, each in the respective author's time zone.
/// </summary>
public sealed record GitSnapshot(string? Branch, string Head, string Subject, long CommitCount, DateOnly FirstDay, DateOnly LastDay);

public static class GitRepository
{
    /// <summary>Reads a trusted repository using the installed Git executable. Requires at least one commit.</summary>
    public static async Task<GitSnapshot> SnapshotAsync(string directory = ".", CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        string path = Path.GetFullPath(directory);

        Task<string> Git(params string[] args) => AutomateProcess.CaptureAsync("git", cancellationToken,
            ["--no-pager", "--no-optional-locks", "-c", "core.hooksPath=/dev/null", "-c", "core.fsmonitor=false",
                "-C", path, .. args]);

        Task<string> Log(string format, string limit, string revision) => Git("log", "--no-show-signature", "--no-color",
            "--no-decorate", "--no-notes", "--no-patch", "--format=" + format, limit, revision, "--");

        string tip = await Log("%H%x00%h%x00%as%x00%s", "-1", "HEAD").ConfigureAwait(false);
        if (tip.Split('\0', 4) is not [string revision, string head, string day, string subject])
            throw new InvalidDataException("Expected a Git commit with its ID, short ID, author date and subject.");

        string branch = await Git("branch", "--no-color", "--show-current").ConfigureAwait(false);
        if (await Git("rev-parse", "--verify", "HEAD").ConfigureAwait(false) != revision)
            throw new InvalidOperationException("Git HEAD changed while reading the branch. Retry the snapshot.");

        // Resolve history from the full ID even if the current branch moves during traversal.
        string count = await Git("rev-list", "--count", revision, "--").ConfigureAwait(false);
        string roots = await Log("%as", "--max-parents=0", revision).ConfigureAwait(false);
        DateOnly firstDay = roots.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(ParseDay).Min();
        return new GitSnapshot(branch.Length == 0 ? null : branch, head, subject.Trim(),
            long.Parse(count, NumberStyles.None, CultureInfo.InvariantCulture), firstDay, ParseDay(day));
    }

    private static DateOnly ParseDay(string day) => DateOnly.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
