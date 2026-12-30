using Automate.NET.Hosting;
using Automate.NET.Runtime;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Automate.NET.Tests;

public class LexicalDiagnosticTests
{
    [TestCase("SAY \"unterminated", "AUTO-LEX-003")]
    [TestCase("CHECK IF [value IS true.", "AUTO-LEX-002")]
    [TestCase("GET TEXT FROM {file.txt", "AUTO-LEX-001")]
    [TestCase("SAY \"bad\\qescape\".", "AUTO-LEX-004")]
    public void Lexer_errors_are_reported_through_engine_check(string source, string code)
    {
        using ServiceProvider host = AutomateHost.Create();
        AutomateEngine engine = host.GetRequiredService<AutomateEngine>();

        CheckResult check = engine.Check(source);

        Assert.That(check.Success, Is.False);
        Assert.That(check.Parse.Diagnostics.Any(x => x.Code == code), Is.True);
    }
}
