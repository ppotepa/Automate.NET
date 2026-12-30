using Automate.NET.Compiler;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace Automate.NET.Tests;

public sealed class ProcessBindingCompilerTests
{
    private const string Api = "await global::Automate.NET.Hosting.AutomateProcess.CaptureAsync";

    [Test]
    public void Process_bindings_preserve_arguments_trivia_and_newlines()
    {
        const string input = """
            var flag = true;
            if (flag)
            {
                branch := $git rev-parse --abbrev-ref HEAD; // keep
                @class := $"my tool" "file name" "" "x\"y" "a;b" --format=%s C:\data;
                Console.WriteLine(branch + @class);
            }
            """;
        string expected = $$"""
            var flag = true;
            if (flag)
            {
                var branch = {{Api}}("git", "rev-parse", "--abbrev-ref", "HEAD"); // keep
                var @class = {{Api}}("my tool", "file name", "", "x\"y", "a;b", "--format=%s", "C:\\data");
                Console.WriteLine(branch + @class);
            }
            """;
        string actual = ProcessBindings.Translate(input);
        Assert.That(actual, Is.EqualTo(expected));
        Assert.That(CSharpSyntaxTree.ParseText(actual).GetDiagnostics(), Is.Empty);
        Assert.That(ProcessBindings.Translate(actual), Is.EqualTo(actual));
    }

    [Test]
    public void Ordinary_CSharp_remains_unchanged_including_multiline_literals_and_inactive_code()
    {
        const string input = """"
            // branch := $git log;
            /*
            branch := $git log;
            */
            var text = @"heading
            branch := $git status;
            ";
            var raw = $$"""
            branch := $git status;
            {{text}}
            """;
            string s = $"example := $git {raw};";
            #if NEVER
            bad := $;
            #endif
            var value = 7 / 2;
            """";
        Assert.That(ProcessBindings.Translate(input), Is.EqualTo(input));
        Assert.That(ProcessBindings.Translate(input + "\nbranch := $git status;"),
            Is.EqualTo(input + $"\nvar branch = {Api}(\"git\", \"status\");"));
    }

    [Test]
    public void Symbols_and_CRLF_are_preserved()
    {
        const string input = "#if EXECUTE\r\noutput := $dotnet;\r\n#endif\r\n";
        Assert.That(ProcessBindings.Translate(input), Is.EqualTo(input));
        Assert.That(ProcessBindings.Translate(input, ["EXECUTE"]),
            Is.EqualTo($"#if EXECUTE\r\nvar output = {Api}(\"dotnet\");\r\n#endif\r\n"));
    }

    [TestCase("x := $;")]
    [TestCase("x := $\"\";")]
    [TestCase("x := git;")]
    [TestCase("x := $git")]
    [TestCase("x := $git \"unterminated;")]
    [TestCase("x := $git \"a\"b;")]
    [TestCase("x := $git | sort;")]
    [TestCase("x := $git status // comment;")]
    [TestCase("x := $git; y := $git;")]
    public void Malformed_bindings_fail_on_the_original_line(string source)
    {
        var error = Assert.Throws<BindingSyntaxException>(() => ProcessBindings.Translate("// note\n  " + source));
        Assert.That(error!.Line, Is.EqualTo(2));
        Assert.That(error.Column, Is.GreaterThan(2));
    }
}
