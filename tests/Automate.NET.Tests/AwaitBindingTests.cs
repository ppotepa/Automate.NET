using Automate.NET.Compiler;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace Automate.NET.Tests;

public sealed class AwaitBindingTests
{
    private static string Translate(string source) =>
        ProcessBindings.Translate(source, ["ACTIVE"], BindingExperiments.Await);

    [Test]
    public void The_default_grammar_still_rejects_non_process_bindings()
    {
        Assert.Throws<BindingSyntaxException>(() => ProcessBindings.Translate("item := LoadAsync();"));
    }

    [TestCase("LoadAsync<Item>(path, ct)")]
    [TestCase("cached ?? GetDefaultAsync()")]
    [TestCase("shouldWait ? first : second")]
    [TestCase("Task.Run(() => { var i = 3; return i; })")]
    [TestCase("LoadAsync($\"x;y {1 + 1}\").ConfigureAwait(false)")]
    [TestCase("/* fan in */ Task.WhenAll(a, b)")]
    [TestCase("Task.FromResult(\";\") /* note */")]
    public void CSharp_is_preserved_and_the_whole_expression_is_awaited(string rhs)
    {
        string source = $"  @class := {rhs}; // same line\r\nreturn @class;\r\n";
        string actual = Translate(source);
        Assert.That(actual, Is.EqualTo($"  var @class = await ({rhs}); // same line\r\nreturn @class;\r\n"));
        Assert.That(CSharpSyntaxTree.ParseText(actual).GetDiagnostics(), Is.Empty);
        Assert.That(Translate(actual), Is.EqualTo(actual));
    }

    [Test]
    public void Bindings_can_mix_with_processes_and_conditional_compilation()
    {
        const string input = """"
            #if ACTIVE
            result := GetFromLibrary();
            #else
            ignored := ;
            #endif
            var raw = """
            unchanged := Foo();
            """;
            /* ignored := Missing(); */
            head := $git log -1 "--format=%h %s";
            """";
        string expected = input.Replace("result := GetFromLibrary();", "var result = await (GetFromLibrary());")
            .Replace("head := $git log -1 \"--format=%h %s\";",
                "var head = await global::Automate.NET.Hosting.AutomateProcess.CaptureAsync(\"git\", \"log\", \"-1\", \"--format=%h %s\");");
        Assert.That(Translate(input), Is.EqualTo(expected));
    }

    [TestCase("x := ;")]
    [TestCase("x := Foo()")]
    [TestCase("x := Foo(); Console.WriteLine(x);")]
    [TestCase("x := Foo(\"unterminated);")]
    [TestCase("x := Bar(); y := Foo();")]
    public void Failures_refer_to_the_original_file_line(string input)
    {
        var ex = Assert.Throws<BindingSyntaxException>(() => Translate("// Note\n" + input));
        Assert.That(ex!.Line, Is.EqualTo(2));
        Assert.That(ex.Column, Is.GreaterThan(1));
    }
}
