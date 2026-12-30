using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Automate.NET.Compiler;

public sealed class BindingSyntaxException(int line, int column, string message) : Exception(message)
{
    public int Line { get; } = line;
    public int Column { get; } = column;
}

[Flags]
public enum BindingExperiments
{
    None = 0,
    Await = 1,
    Pair = 2,
    Arguments = 4
}

public static class ProcessBindings
{
    // Let the C# lexer decide which lines are active code. A textual search alone
    // would also rewrite comments, raw strings and disabled preprocessor regions.
    public static string Translate(string source, IEnumerable<string>? defines = null)
        => Translate(source, defines, BindingExperiments.None);

    public static string Translate(string source, IEnumerable<string>? defines, BindingExperiments experiments)
    {
        if (!source.Contains(":=", StringComparison.Ordinal))
            return source;

        SourceText text = SourceText.From(source);
        var changes = new List<TextChange>();
        var options = CSharpParseOptions.Default.WithPreprocessorSymbols(defines ?? []);
        // Roslyn 4.14's token cursor can skip a whole recognized binding while keeping
        // #if state. Lexing process arguments as C# can misread #42 as a directive
        // or a quoted executable as the start of an interpolated string.
#pragma warning disable RSEXPERIMENTAL003
        using var parser = SyntaxFactory.CreateTokenParser(text, options);
#pragma warning restore RSEXPERIMENTAL003
        while (true)
        {
            SyntaxToken token = parser.ParseNextToken().Token;
            if (token.IsKind(SyntaxKind.EndOfFileToken))
                break;
            if (!token.IsKind(SyntaxKind.IdentifierToken))
                continue;

            TextLine line = text.Lines.GetLineFromPosition(token.SpanStart);
            if (!source.AsSpan(line.Start, token.SpanStart - line.Start).IsWhiteSpace())
                continue;

            int position = token.Span.End;
            SkipSpace(source, ref position, line.End);
            if (token.Text == "parallel" && position < line.End && source[position] == '(')
            {
                if (TryPair(source, line, token, position, options, experiments.HasFlag(BindingExperiments.Pair)) is TextChange pair)
                {
                    changes.Add(pair);
                    parser.SkipForwardTo(line.EndIncludingLineBreak);
                }
                continue;
            }
            if (!source.AsSpan(position, line.End - position).StartsWith(":=", StringComparison.Ordinal))
                continue;

            position += 2;
            SkipSpace(source, ref position, line.End);
            changes.Add(experiments.HasFlag(BindingExperiments.Await) && position < line.End && source[position] != '$'
                ? ParseAwait(source, line, token, position, options)
                : ParseBinding(source, line, token, position, experiments.HasFlag(BindingExperiments.Arguments)));
            parser.SkipForwardTo(line.EndIncludingLineBreak);
        }
        return changes.Count == 0 ? source : text.WithChanges(changes).ToString();
    }

    private static LocalDeclarationStatementSyntax Initializer(string rhs, TextLine line, int position, CSharpParseOptions options)
    {
        // Parse in initializer context so "flag ? x : y" isn't read as a
        // nullable type declaration. Nested lambdas can contain semicolons.
        if (SyntaxFactory.ParseStatement(InitializerPrefix + rhs, options: options) is not LocalDeclarationStatementSyntax statement ||
            statement.ContainsDiagnostics || statement.SemicolonToken.IsMissing || statement.Declaration.Variables.Count != 1)
        {
            throw new BindingSyntaxException(line.LineNumber + 1, position - line.Start + 1,
                "Expected one awaitable expression followed by ';' on the same line.");
        }

        return statement;
    }

    private const string InitializerPrefix = "var result = ";

    private static TextChange ParseAwait(string source, TextLine line, SyntaxToken name, int position, CSharpParseOptions options)
    {
        string rhs = source[position..line.End];
        var statement = Initializer(rhs, line, position, options);
        int end = statement.SemicolonToken.SpanStart - InitializerPrefix.Length;
        return new TextChange(TextSpan.FromBounds(name.SpanStart, position + end),
            $"var {name.Text} = await ({rhs[..end]})");
    }

    private static TextChange? TryPair(string source, TextLine line, SyntaxToken start, int position,
        CSharpParseOptions options, bool enabled)
    {
        // Never reserve a C# identifier. Only a tuple followed by := selects this experiment.
        var left = SyntaxFactory.ParseExpression(source[position..line.End], options: options, consumeFullText: false);
        position += left.Span.End;
        SkipSpace(source, ref position, line.End);
        if (!source.AsSpan(position, line.End - position).StartsWith(":=", StringComparison.Ordinal))
            return null;
        if (!enabled)
            throw new BindingSyntaxException(line.LineNumber + 1, start.SpanStart - line.Start + 1,
                "Parallel bindings require --experimental-pair in the standalone compiler.");

        if (left is not TupleExpressionSyntax names || left.ContainsDiagnostics || names.Arguments.Count != 2 ||
            names.Arguments.Any(a => a.NameColon is not null || a.Expression is not IdentifierNameSyntax))
            throw new BindingSyntaxException(line.LineNumber + 1, start.SpanStart - line.Start + 1,
                "Expected parallel (first, second) before ':='.");

        position += 2;
        SkipSpace(source, ref position, line.End);
        var statement = Initializer(source[position..line.End], line, position, options);
        if (statement.Declaration.Variables[0].Initializer?.Value is not TupleExpressionSyntax tasks ||
            tasks.Arguments.Count != 2 || tasks.Arguments.Any(a => a.NameColon is not null))
            throw new BindingSyntaxException(line.LineNumber + 1, position - line.Start + 1,
                "Expected a pair of operations such as (LoadAsync(), CountAsync()).");

        int end = position + statement.SemicolonToken.SpanStart - InitializerPrefix.Length;
        return new TextChange(TextSpan.FromBounds(start.SpanStart, end),
            $"var {names} = await global::Automate.NET.Hosting.AutomateTasks.BothAsync(" +
            $"() => {tasks.Arguments[0].Expression}, () => {tasks.Arguments[1].Expression})");
    }

    private static TextChange ParseBinding(string source, TextLine line, SyntaxToken name, int position, bool experimentalArguments)
    {
        BindingSyntaxException Error(string message) => new(line.LineNumber + 1, position - line.Start + 1, message);

        if (position == line.End || source[position] != '$')
            throw Error("Expected a process binding such as 'branch := $git status;'.");
        position++;
        if (position == line.End || char.IsWhiteSpace(source[position]) || source[position] == ';')
            throw Error("Expected a program name immediately after '$'.");

        var parts = new List<string>();
        bool hasVariable = false;
        while (position < line.End && source[position] != ';')
        {
            if (experimentalArguments && source[position] == '$')
            {
                if (parts.Count == 0)
                    throw Error("The program name must be a literal.");
                var identifier = SyntaxFactory.ParseToken(source[(position + 1)..line.End]);
                if (!identifier.IsKind(SyntaxKind.IdentifierToken) || identifier.ContainsDiagnostics || identifier.Span.Start != 0)
                    throw Error("Expected a string variable immediately after '$'.");
                position += 1 + identifier.Span.Length;
                if (position < line.End && !char.IsWhiteSpace(source[position]) && source[position] != ';')
                    throw Error("A variable must occupy a whole argument.");
                hasVariable = true;
                parts.Add(identifier.Text);
                SkipSpace(source, ref position, line.End);
                continue;
            }

            string value;
            if (source[position] == '"')
            {
                SyntaxToken literal = SyntaxFactory.ParseToken(source[position..line.End]);
                if (!literal.IsKind(SyntaxKind.StringLiteralToken) || literal.ContainsDiagnostics)
                    throw Error("Expected a complete double-quoted C# string literal.");
                value = literal.ValueText;
                position += literal.Span.Length;
                if (position < line.End && !char.IsWhiteSpace(source[position]) && source[position] != ';')
                    throw Error("Separate arguments with whitespace.");
            }
            else
            {
                int start = position;
                if (source.AsSpan(position).StartsWith("//", StringComparison.Ordinal))
                    throw Error("End the binding with ';' before a comment, or quote the argument.");
                while (position < line.End && !char.IsWhiteSpace(source[position]) && source[position] != ';')
                {
                    if ("\"'|&<>$".Contains(source[position]) || source.AsSpan(position).StartsWith("/*", StringComparison.Ordinal))
                        throw Error("Quote this literal argument. Shell expressions are not supported.");
                    position++;
                }
                value = source[start..position];
            }

            if (parts.Count == 0 && string.IsNullOrWhiteSpace(value))
                throw Error("The program name cannot be empty.");
            if (value.Contains('\0'))
                throw Error("Process arguments cannot contain NUL.");
            parts.Add(SymbolDisplay.FormatLiteral(value, quote: true));
            SkipSpace(source, ref position, line.End);
        }
        if (position == line.End)
            throw Error("End the process binding with ';' on the same line.");

        int end = ++position;
        SkipSpace(source, ref position, line.End);
        if (position < line.End && !source.AsSpan(position).StartsWith("//", StringComparison.Ordinal))
            throw Error("Put the following statement on a new line.");
        // A sole variable must not select the CancellationToken overload or expand a string[].
        string arguments = hasVariable
            ? $"{parts[0]}, new string[] {{ {string.Join(", ", parts.Skip(1))} }}"
            : string.Join(", ", parts);
        return new TextChange(TextSpan.FromBounds(name.SpanStart, end),
            $"var {name.Text} = await global::Automate.NET.Hosting.AutomateProcess.CaptureAsync({arguments});");
    }

    private static void SkipSpace(string source, ref int position, int end)
    {
        while (position < end && char.IsWhiteSpace(source[position]))
            position++;
    }
}
