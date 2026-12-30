using Automate.NET.Core;
using Automate.NET.Git;
using Automate.NET.Hosting;
using NUnit.Framework;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Automate.NET.Tests;

public sealed class GitSnapshotTests
{
    private DirectoryInfo _temporary = null!;

    [SetUp]
    public void CreateDirectory() => _temporary = Directory.CreateTempSubdirectory("automate git test ");

    [TearDown]
    public void DeleteDirectory() => _temporary.Delete(recursive: true);

    [Test]
    public async Task Snapshot_matches_repository_report_and_handles_detached_HEAD_without_checkout()
    {
        string path = Path.Combine(_temporary.FullName, "copy with spaces");
        await RunGit("clone", "--shared", "--no-checkout", "--no-tags", "--", RepositoryRoot(), path);
        string revision = await RunGit("-C", path, "rev-parse", "HEAD");
        await RunGit("-C", path, "update-ref", "refs/heads/test/snapshot-check", revision);
        await RunGit("-C", path, "symbolic-ref", "HEAD", "refs/heads/test/snapshot-check");

        GitSnapshot report = await GitRepository.SnapshotAsync(path);
        Assert.That(report.Branch, Is.EqualTo("test/snapshot-check"));
        Assert.That(report.Head, Is.EqualTo(await RunGit("-C", path, "rev-parse", "--short", revision)));
        Assert.That(report.Subject, Is.EqualTo(await RunGit("-C", path, "log", "-1", "--format=%s", revision, "--")));
        Assert.That(report.CommitCount.ToString(CultureInfo.InvariantCulture),
            Is.EqualTo(await RunGit("-C", path, "rev-list", "--count", revision, "--")));
        string roots = await RunGit("-C", path, "log", "--max-parents=0", "--format=%as", revision, "--");
        Assert.That(report.FirstDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Is.EqualTo(roots.Split('\n', StringSplitOptions.TrimEntries).Order(StringComparer.Ordinal).First()));
        Assert.That(report.LastDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Is.EqualTo(await RunGit("-C", path, "log", "-1", "--format=%as", revision, "--")));

        await RunGit("-C", path, "update-ref", "--no-deref", "HEAD", revision);
        GitSnapshot detached = await GitRepository.SnapshotAsync(path);
        Assert.That(detached, Is.EqualTo(report with
        {
            Branch = null
        }));
        Assert.That(File.Exists(Path.Combine(path, ".git", "index")), Is.False);
    }

    [Test]
    public async Task Refs_named_HEAD_do_not_hide_the_branch_or_turn_detached_into_attached()
    {
        string path = Path.Combine(_temporary.FullName, "shadow refs");
        await RunGit("clone", "--shared", "--no-checkout", "--no-tags", "--", RepositoryRoot(), path);
        string revision = await RunGit("-C", path, "rev-parse", "HEAD");
        await RunGit("-C", path, "update-ref", "refs/tags/HEAD", revision);
        await RunGit("-C", path, "update-ref", "refs/heads/HEAD", revision);
        await RunGit("-C", path, "symbolic-ref", "HEAD", "refs/heads/HEAD");
        GitSnapshot attached = await GitRepository.SnapshotAsync(path);
        Assert.That(attached.Branch, Is.EqualTo("HEAD"));

        await RunGit("-C", path, "update-ref", "--no-deref", "HEAD", revision);
        GitSnapshot detached = await GitRepository.SnapshotAsync(path);
        Assert.That(detached.Branch, Is.Null);
        Assert.That(detached.Head, Is.EqualTo(attached.Head));

        await RunGit("-C", path, "symbolic-ref", "HEAD", "refs/heads/unborn");
        Assert.ThrowsAsync<ExecutionFailureException>(() => GitRepository.SnapshotAsync(path));
    }

    [Test]
    public async Task Repository_without_commits_returns_the_process_failure()
    {
        await RunGit("init", "--quiet", _temporary.FullName);
        var failure = Assert.ThrowsAsync<ExecutionFailureException>(() => GitRepository.SnapshotAsync(_temporary.FullName));
        Assert.That(failure!.Code, Is.EqualTo("AUTO-PROC-004"));
    }

    [Test]
    public void Snapshot_rejects_empty_directories_and_honors_cancellation_before_access()
    {
        Assert.ThrowsAsync<ArgumentException>(() => GitRepository.SnapshotAsync(""));
        Assert.CatchAsync<OperationCanceledException>(() =>
            GitRepository.SnapshotAsync(_temporary.FullName, new CancellationToken(canceled: true)));
    }

    private static Task<string> RunGit(params string[] args) => AutomateProcess.CaptureAsync("git",
        ["--no-pager", "-c", "core.hooksPath=/dev/null", "-c", "core.fsmonitor=false",
            "-c", "log.showSignature=false", "-c", "color.ui=false", .. args]);

    private static string RepositoryRoot([CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", ".."));
}
