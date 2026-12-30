using Automate.NET.Hosting;
using Automate.NET.Runtime;
using Automate.NET.Standard.Process;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Automate.NET.Tests;

public class ProcessSpecTests
{
    [Test]
    public async Task Process_spec_is_created_from_typed_command_line()
    {
        using ServiceProvider host = AutomateHost.Create();
        AutomateEngine engine = host.GetRequiredService<AutomateEngine>();

        RuntimeResult result = await engine.RunAsync("CREATE PROCESS FROM \"dotnet\" WITH \"--info\" INTO [spec].");

        Assert.That(result.Success, Is.True, string.Join("; ", result.Diagnostics.Select(x => x.Message)));
        Assert.That(result.State.Variables["spec"], Is.TypeOf<ProcessSpec>());
        Assert.That(((ProcessSpec)result.State.Variables["spec"]!).FileName, Is.EqualTo("dotnet"));
        Assert.That(((ProcessSpec)result.State.Variables["spec"]!).Arguments, Is.EqualTo("--info"));
    }

    [Test]
    public async Task Process_spec_preserves_multiple_language_arguments()
    {
        using ServiceProvider host = AutomateHost.Create();
        RuntimeResult result = await host.GetRequiredService<AutomateEngine>()
            .RunAsync("CREATE PROCESS FROM \"dotnet\" WITH \"--info\", \"--version\" INTO [spec].");

        Assert.That(result.Success, Is.True, string.Join("; ", result.Diagnostics.Select(x => x.Message)));
        ProcessSpec spec = (ProcessSpec)result.State.Variables["spec"]!;
        Assert.That(spec.ArgumentList, Is.EqualTo(new[] { "--info", "--version" }));
    }
}
