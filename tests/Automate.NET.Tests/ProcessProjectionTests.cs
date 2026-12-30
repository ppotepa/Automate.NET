using Automate.NET.Core;
using Automate.NET.Standard.Process;
using NUnit.Framework;

namespace Automate.NET.Tests;

public sealed class ProcessProjectionTests
{
    [Test]
    public async Task Duration_projection_returns_process_duration()
    {
        var expected = TimeSpan.FromMilliseconds(125);
        var result = await new GetProcessDuration(new ProcessResult(0, "out", string.Empty, expected))
            .ExecuteAsync(new VerbExecutionContext(null, new Dictionary<string, object?>(), null));

        Assert.That(result, Is.EqualTo(expected));
    }
}
