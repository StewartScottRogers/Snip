namespace Snip.Bat.Syntax.Highlighting;

/// <summary>Splits a parsed line into runs of text that each carry one set of scopes.</summary>
public static class ScopedTextSplitter
{
    /// <summary>Applies <paramref name="changes"/> to <paramref name="stack"/> in order and returns the line's text cut at every change.</summary>
    /// <param name="line">The line <see cref="SyntaxLineParser.ParseLine"/> parsed.</param>
    /// <param name="changes">The changes it returned.</param>
    /// <param name="stack">The scope stack carried from the previous line; it is left as the line ends.</param>
    /// <returns>The non-empty runs of text in order, each with the scopes in effect over it.</returns>
    public static IReadOnlyList<ScopedText> Split(string line, IReadOnlyList<ScopeStackChange> changes, ScopeStack stack)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(changes);
        ArgumentNullException.ThrowIfNull(stack);
        List<ScopedText> runs = [];
        int position = 0;
        foreach (ScopeStackChange change in changes)
        {
            AddRun(line, position, change.Index, stack, runs);
            position = Math.Max(position, change.Index);
            stack.Apply(change.Operation);
        }

        AddRun(line, position, line.Length, stack, runs);
        return runs;
    }

    private static void AddRun(string line, int start, int end, ScopeStack stack, List<ScopedText> runs)
    {
        if (end > start)
        {
            runs.Add(new ScopedText(line[start..end], [.. stack.Scopes]));
        }
    }
}
