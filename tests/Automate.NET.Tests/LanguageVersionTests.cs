using Automate.NET.Core;
using Automate.NET.Hosting;
using Automate.NET.Syntax;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Automate.NET.Tests;

public class LanguageContractTests
{
    [Test]
    public void Formal_grammar_uses_the_single_language_contract()
    {
        using ServiceProvider host = AutomateHost.Create();
        _ = host.GetRequiredService<LanguageSnapshot>();

        Assert.That(AutomateLanguageContract.Id, Is.EqualTo("automate.net"));
        Assert.That(AutomateGrammar.GrammarId, Is.EqualTo(AutomateLanguageContract.Id));
        Assert.That(AutomateGrammar.Ebnf, Does.Contain("result-binding"));
    }
}
