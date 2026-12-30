using Automate.NET.Compiler;
using Automate.NET.Hosting;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace Automate.NET.Tests;

public sealed class ArgumentBindingTests
{
    private static string Translate(string source) =>
        ProcessBindings.Translate(source, ["ACTIVE"], experimentalAwait: false, experimentalArguments: true);

    [Test]
    public void Only_unquoted_whole_arguments_reference_variables()
    {
        const string input = """
            #if ACTIVE
              hit := $git grep -e $wzór -- $@class "$price" ""; // ok
            #else
              ignored := $git $;
            #endif
            """;
        const string expected = """
            #if ACTIVE
              var hit = await global::Automate.NET.Hosting.AutomateProcess.CaptureAsync("git", new string[] { "grep", "-e", wzór, "--", @class, "$price", "" }); // ok
            #else
              ignored := $git $;
            #endif
            """;
        Assert.That(Translate(input), Is.EqualTo(expected));
        Assert.That(Translate(expected), Is.EqualTo(expected));
        const string quoted = "result := $git \"$name\";";
        Assert.That(Translate(quoted), Is.EqualTo(ProcessBindings.Translate(quoted)));
        Assert.Throws<BindingSyntaxException>(() => ProcessBindings.Translate("result := $git $name;"));
    }

    [TestCase("$$program status")]
    [TestCase("$git $")]
    [TestCase("$git $ name")]
    [TestCase("$git $42")]
    [TestCase("$git $class")]
    [TestCase("$git $$name")]
    [TestCase("$git --flag=$value")]
    [TestCase("$git $name.foo")]
    [TestCase("$git $name/part")]
    [TestCase("$git $name$other")]
    [TestCase("$git $name()")]
    [TestCase("$git $(call)")]
    [TestCase("$git ${name}")]
    [TestCase("$git \"a\\0b\"")]
    public void Unsafe_or_incomplete_arguments_report_the_original_line(string command)
    {
        var error = Assert.Throws<BindingSyntaxException>(() => Translate("// before\n  value := " + command + ";"));
        Assert.That(error!.Line, Is.EqualTo(2));
        Assert.That(error.Column, Is.GreaterThan(2));
    }

    [TestCase("string", true)]
    [TestCase("string[]", false)]
    [TestCase("System.Threading.CancellationToken", false)]
    [TestCase("int", false)]
    public void A_sole_variable_is_one_string_and_cannot_switch_overloads(string type, bool valid)
    {
        string code = Translate($"{type} value = default!;\nresult := $git $value;");
        var compilation = CSharpCompilation.Create("ArgumentTest", [CSharpSyntaxTree.ParseText(code)],
            new[] { typeof(object).Assembly, typeof(IServiceProvider).Assembly, typeof(AutomateProcess).Assembly,
                typeof(Standard.Process.ProcessSpec).Assembly, global::System.Reflection.Assembly.Load("System.Runtime") }
                .Select(assembly => MetadataReference.CreateFromFile(assembly.Location)),
            new CSharpCompilationOptions(OutputKind.ConsoleApplication));
        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        if (valid)
            Assert.That(errors, Is.Empty);
        else
            Assert.That(errors.Select(d => d.Id), Is.EqualTo(new[] { "CS0029" }));
    }
}
