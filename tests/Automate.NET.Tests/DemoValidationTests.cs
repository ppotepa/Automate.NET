using Automate.NET.Hosting;
using Automate.NET.Runtime;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using System.Text.RegularExpressions;

namespace Automate.NET.Tests;

public sealed class DemoValidationTests
{
    [Test]
    public async Task Readme_examples_bind_against_the_standard_language()
    {
        string readme = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "README.md"));
        MatchCollection examples = Regex.Matches(readme, @"(?ms)^```auto\r?\n(.*?)^```\r?$");
        Assert.That(examples, Is.Not.Empty);
        using ServiceProvider host = AutomateHost.Create();
        AutomateEngine engine = host.GetRequiredService<AutomateEngine>();
        foreach (Match example in examples)
        {
            string source = example.Groups[1].Value;
            CheckResult check = engine.Check(source);
            Assert.That(check.Success, Is.True, () => engine.Explain(source));
        }
    }

    [Test]
    public async Task Every_demo_is_valid_against_the_production_engine()
    {
        string directory = Path.Combine(AppContext.BaseDirectory, "demo");
        string[] files = Directory.GetFiles(directory, "*.auto").OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        Assert.That(files, Is.Not.Empty, $"No demo programs were copied to {directory}.");

        using ServiceProvider host = AutomateHost.Create();
        AutomateEngine engine = host.GetRequiredService<AutomateEngine>();

        foreach (string file in files)
        {
            string source = await File.ReadAllTextAsync(file);
            CheckResult check = engine.Check(source);
            Assert.That(check.Success, Is.True, $"{Path.GetFileName(file)}: {string.Join("; ", check.Bound?.Diagnostics.Select(x => x.Message) ?? Array.Empty<string>())}");

            string formatted = engine.Format(source);
            Assert.That(engine.Format(formatted), Is.EqualTo(formatted), $"Formatter is not idempotent for {Path.GetFileName(file)}.");
        }
    }
}
