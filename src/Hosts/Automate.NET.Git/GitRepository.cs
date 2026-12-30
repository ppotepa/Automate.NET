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

        // Read a digest before the branch, then compare it with the tip captured afterwards.
        string identity = await Git("rev-parse", "--revs-only", "HEAD", "--symbolic-full-name", "HEAD", "--").ConfigureAwait(false);
        string[] fields = identity.Split('\n', StringSplitOptions.TrimEntries);
        const string prefix = "refs/heads/";
        string? branch;
        if (fields is [_, "HEAD"])
            branch = null;
        else if (fields is [_, string name] && name.StartsWith(prefix, StringComparison.Ordinal) && name != prefix + "HEAD")
            branch = name[prefix.Length..];
        else
        {
            // A tag or branch named HEAD can suppress the symbolic line even when rev-parse succeeds.
            string current = await Git("branch", "--no-color", "--show-current").ConfigureAwait(false);
            branch = current.Length == 0 ? null : current;
            if (branch is not null && await Git("show-ref", "--verify", "--hash", prefix + branch).ConfigureAwait(false) != fields[0])
                throw HeadChanged();
        }

        string tip = await Log("%H%x00%h%x00%as%x00%s", "-1", "HEAD").ConfigureAwait(false);
        if (tip.Split('\0', 4) is not [string revision, string head, string day, string subject])
            throw new InvalidDataException("Expected a Git commit with its ID, short ID, author date and subject.");

        if (revision != fields[0])
            throw HeadChanged();

        // Resolve history from the full ID even if the current branch moves during traversal.
        var (count, roots) = await AutomateTasks.BothAsync(
            () => Git("rev-list", "--count", revision, "--"),
            () => Log("%as", "--max-parents=0", revision)).ConfigureAwait(false);
        DateOnly firstDay = roots.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(ParseDay).Min();
        return new GitSnapshot(branch, head, subject.Trim(),
            long.Parse(count, NumberStyles.None, CultureInfo.InvariantCulture), firstDay, ParseDay(day));
    }

    private static InvalidOperationException HeadChanged() => new("Git HEAD changed while reading the branch. Retry the snapshot.");
    private static DateOnly ParseDay(string day) => DateOnly.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
