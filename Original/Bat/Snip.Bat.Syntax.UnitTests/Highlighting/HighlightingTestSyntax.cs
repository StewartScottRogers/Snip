using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Syntax.Highlighting;

/// <summary>Loads definitions written for the tests and parses lines with them into readable runs.</summary>
internal static class HighlightingTestSyntax
{
    public static SyntaxDefinition Load(string contexts, string name = "Test", string scope = "source.t")
        => SyntaxDefinitionLoader.Load($"%YAML 1.2\n---\nname: {name}\nscope: {scope}\ncontexts:\n{contexts.ReplaceLineEndings("\n")}\n", name);

    public static void AssertRuns(string[] expected, string[] actual)
        => Assert.AreEqual(string.Join(" | ", expected), string.Join(" | ", actual));

    public static string[] Parse(string contexts, params string[] lines)
    {
        SyntaxDefinition syntax = Load(contexts);
        return ParseWith(new LinkedSyntaxSet([syntax]), syntax, lines);
    }

    public static string[] ParseWith(LinkedSyntaxSet syntaxes, SyntaxDefinition syntax, params string[] lines)
    {
        SyntaxLineParser parser = new(syntaxes, syntax);
        ScopeStack stack = new();
        List<string> runs = [];
        foreach (string line in lines)
        {
            runs.AddRange(ScopedTextSplitter.Split(line, parser.ParseLine(line), stack).Select(run => run.ToString().Replace("\n", "\\n", StringComparison.Ordinal)));
        }

        return [.. runs];
    }
}
