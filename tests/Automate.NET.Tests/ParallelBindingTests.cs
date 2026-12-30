using Automate.NET.Compiler;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace Automate.NET.Tests;

public sealed class ParallelBindingTests
{
    private static string Translate(string code) =>
        ProcessBindings.Translate(code, ["ENABLED"], BindingExperiments.Await | BindingExperiments.Pair);

    [Test]
    public void Starts_the_factories_with_the_original_expressions_and_keeps_source_lines()
    {
        const string input = """
            #if ENABLED
              parallel (@first, second) := (ReadAsync<A, B>("a,b;c"), Task.Run(() => { int x = 1; return x; })); // done
            #else
              parallel (bad, names) := ;
            #endif
            """;
        const string expected = """
            #if ENABLED
              var (@first, second) = await global::Automate.NET.Hosting.AutomateTasks.BothAsync(() => ReadAsync<A, B>("a,b;c"), () => Task.Run(() => { int x = 1; return x; })); // done
            #else
              parallel (bad, names) := ;
            #endif
            """;
        string actual = Translate(input);
        Assert.That(actual, Is.EqualTo(expected));
        Assert.That(Translate(actual), Is.EqualTo(actual));
        var options = CSharpParseOptions.Default.WithPreprocessorSymbols("ENABLED");
        Assert.That(CSharpSyntaxTree.ParseText(actual, options).GetDiagnostics(), Is.Empty);
        var error = Assert.Throws<BindingSyntaxException>(() => ProcessBindings.Translate(input, ["ENABLED"]));
        Assert.That(error!.Message, Does.Contain("--experimental-pair"));
        Assert.That(error.Line, Is.EqualTo(2));
    }

    [TestCase("parallel (first, second) := (Do(), Other(), TooMany());")]
    [TestCase("parallel (first, second, third) := (Do(), Other());")]
    [TestCase("parallel (a.b, b) := (Do(), Other());")]
    [TestCase("parallel (x, y) := A();")]
    [TestCase("parallel (x, y) := (A(), B())")]
    [TestCase("parallel (x, y) := (A(), B()); Run();")]
    [TestCase("parallel (x, y) := (left: A(), B());")]
    public void Invalid_pairs_point_to_the_original_line(string source)
    {
        var error = Assert.Throws<BindingSyntaxException>(() => Translate("// before\n" + source));
        Assert.That(error!.Line, Is.EqualTo(2));
    }

    [Test]
    public void Disabled_pairs_require_an_explicit_option_instead_of_emitting_invalid_CSharp()
    {
        const string code = "parallel (left, right) := (Read(), Write());";
        var error = Assert.Throws<BindingSyntaxException>(() => ProcessBindings.Translate(code));
        Assert.That(error!.Column, Is.EqualTo(1));
        Assert.That(error.Message, Does.Contain("--experimental-pair"));
    }

    [Test]
    public void Parallel_is_not_reserved_and_textual_occurrences_are_ignored()
    {
        const string input = """"
            void parallel(string key, int value) { }
            parallel ("let := caller", 1);
            // parallel (x, y) := (X(), Y());
            var raw = """
            parallel (x, y) := (X(), Y());
            """;
            """";
        Assert.That(Translate(input), Is.EqualTo(input));
    }
}
