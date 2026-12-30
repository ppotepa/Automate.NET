using Automate.NET.Hosting;
using Automate.NET.Runtime;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Automate.NET.Tests;

public class CommentFormattingTests
{
    [Test]
    public void Formatter_preserves_root_and_block_comments()
    {
        using ServiceProvider host = AutomateHost.Create();
        AutomateEngine engine = host.GetRequiredService<AutomateEngine>();
        string source = """
            # prepare value
            CHECK IF true INTO [ok]. # branch decision
            IF [ok] IS true, THEN
                # inside block
                CHECK IF true.
            END IF.
            """;

        string formatted = engine.Format(source);

        Assert.That(formatted, Does.Contain("# prepare value"));
        Assert.That(formatted, Does.Contain("# branch decision"));
        Assert.That(formatted, Does.Contain("# inside block"));
        Assert.That(engine.Format(formatted), Is.EqualTo(formatted));
    }
}
