using Automate.NET.Hosting;
using Automate.NET.OutputProjectionFixture;
using Automate.NET.Runtime;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Automate.NET.Tests;

public class AsRoleDisambiguationTests
{
    [Test]
    public async Task AS_variable_is_a_semantic_role_when_the_pattern_declares_AS()
    {
        using ServiceProvider host = CreateHost();
        AutomateEngine engine = host.GetRequiredService<AutomateEngine>();
        var state = new RuntimeState();
        state.SetVariable("representation", "JSON");

        RuntimeResult result = await engine.RunAsync("INTERPRET \"payload\" AS [representation] INTO [result].", state);

        Assert.That(result.Success, Is.True, string.Join("; ", result.Diagnostics.Select(x => x.Message)));
        Assert.That(result.State.Variables["result"], Is.EqualTo("JSON:payload"));
    }

    [Test]
    public void AS_without_a_declared_role_is_rejected_as_result_binding()
    {
        using ServiceProvider host = AutomateHost.Create();
        AutomateEngine engine = host.GetRequiredService<AutomateEngine>();

        CheckResult check = engine.Check("SAY \"hello\" AS [result].");

        Assert.That(check.Success, Is.False);
        Assert.That(check.Bound?.Diagnostics.Any(x => x.Code == "AUTO-BIND-010"), Is.True);
    }

    [Test]
    public void AS_role_survives_canonical_formatting_instead_of_becoming_INTO()
    {
        using ServiceProvider host = CreateHost();
        AutomateEngine engine = host.GetRequiredService<AutomateEngine>();

        string formatted = engine.Format("INTERPRET \"payload\" AS [representation] INTO [result].");

        Assert.That(formatted, Is.EqualTo("INTERPRET \"payload\" AS [representation] INTO [result]."));
    }

    private static ServiceProvider CreateHost()
    {
        var options = new AutomateOptions();
        options.Modules.Add(new ProjectionFixtureModule());
        return AutomateHost.Create(options);
    }
}
