namespace Snip.Jq.Parser.UnitTests;

/// <summary>
/// A context-free grammar with yacc's operator precedences, its symbols numbered: the terminals first, in the order
/// given, then the nonterminals in the order their rules start.
/// </summary>
internal sealed class Grammar
{
    private readonly Dictionary<string, int> symbols = new(StringComparer.Ordinal);
    private readonly Dictionary<int, GrammarPrecedence> precedences = [];

    /// <summary>
    /// Reads a grammar.
    /// </summary>
    /// <param name="terminals">The terminals, in the order that numbers them.</param>
    /// <param name="precedences">One precedence declaration a line, the loosest first.</param>
    /// <param name="rules">One rule a line, as <c>Left : symbols</c> or <c>| symbols</c>; the first symbol is the start symbol.</param>
    internal Grammar(string[] terminals, string precedences, string rules)
    {
        TerminalCount = terminals.Length;
        foreach (string terminal in terminals)
        {
            symbols.Add(terminal, symbols.Count);
        }

        ReadPrecedences(precedences);
        string[][] lines = [.. LinesOf(rules)];
        foreach (string[] line in lines.Where(line => line[1] == ":"))
        {
            symbols.Add(line[0], symbols.Count);
        }

        int left = 0;
        foreach (string[] line in lines)
        {
            left = line[0] == "|" ? left : symbols[line[0]];
            Rules.Add(ReadRule(left, line[(line[0] == "|" ? 1 : 2)..]));
        }
    }

    /// <summary>Gets the number of terminals.</summary>
    internal int TerminalCount { get; }

    /// <summary>Gets the number of symbols.</summary>
    internal int SymbolCount => symbols.Count;

    /// <summary>Gets the rules, in order.</summary>
    internal List<GrammarRule> Rules { get; } = [];

    /// <summary>
    /// Gets the precedence of a terminal.
    /// </summary>
    /// <param name="terminal">The terminal.</param>
    /// <returns>Its precedence, or <see langword="null"/> when none is declared.</returns>
    internal GrammarPrecedence? PrecedenceOf(int terminal) => precedences.GetValueOrDefault(terminal);

    private static IEnumerable<string[]> LinesOf(string text) =>
        text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(line => line.Split(' '));

    private void ReadPrecedences(string declarations)
    {
        int level = 0;
        foreach (string[] line in LinesOf(declarations))
        {
            level++;
            foreach (string terminal in line[1..])
            {
                precedences.Add(symbols[terminal], new GrammarPrecedence(level, line[0]));
            }
        }
    }

    private GrammarRule ReadRule(int left, string[] words)
    {
        int marker = Array.IndexOf(words, "%prec");
        string[] names = marker < 0 ? words : words[..marker];
        int[] right = names is ["%empty"] ? [] : [.. names.Select(name => symbols[name])];
        int precedenceTerminal = marker < 0 ? right.LastOrDefault(symbol => symbol < TerminalCount, -1) : symbols[words[marker + 1]];
        return new GrammarRule(left, right, PrecedenceOf(precedenceTerminal));
    }
}
