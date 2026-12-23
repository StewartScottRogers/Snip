using System.Globalization;
using System.Text;

namespace Snip.Jq.Parser.UnitTests;

/// <summary>
/// The tables of <see cref="JqParserTables"/> as they follow from a grammar: the actions of its LALR(1) automaton after
/// the precedences settled the conflicts, one row per state, equal rows held once.
/// </summary>
internal sealed class DerivedParserTables
{
    private readonly Grammar grammar;
    private readonly LalrAutomaton automaton;

    /// <summary>
    /// Derives the tables.
    /// </summary>
    /// <param name="grammar">The grammar.</param>
    /// <exception cref="InvalidOperationException">The precedences leave a conflict.</exception>
    internal DerivedParserTables(Grammar grammar)
    {
        this.grammar = grammar;
        automaton = new LalrAutomaton(grammar);
        List<short[]> actions = [];
        List<short[]> gotos = [];
        for (int state = 0; state < automaton.Transitions.Count; state++)
        {
            actions.Add(ActionRow(state));
            gotos.Add(GotoRow(state));
        }

        (ActionRowOfState, ActionRows) = Share(actions);
        (GotoRowOfState, GotoRows) = Share(gotos);
    }

    /// <summary>Gets the expected <see cref="JqParserTables.ActionRowOfState"/>.</summary>
    internal short[] ActionRowOfState { get; }

    /// <summary>Gets the distinct rows of the expected <see cref="JqParserTables.ActionRows"/>.</summary>
    internal List<short[]> ActionRows { get; }

    /// <summary>Gets the expected <see cref="JqParserTables.GotoRowOfState"/>.</summary>
    internal short[] GotoRowOfState { get; }

    /// <summary>Gets the distinct rows of the expected <see cref="JqParserTables.GotoRows"/>.</summary>
    internal List<short[]> GotoRows { get; }

    /// <summary>Gets the expected <see cref="JqParserTables.RuleLeft"/>.</summary>
    internal short[] RuleLeft => [.. grammar.Rules.Select(rule => (short)rule.Left)];

    /// <summary>Gets the expected <see cref="JqParserTables.RuleLength"/>.</summary>
    internal short[] RuleLength => [.. grammar.Rules.Select(rule => (short)rule.Right.Length)];

    /// <summary>
    /// Writes the arrays as C#, to paste over those of <c>JqParserTables.cs</c> after the grammar changed.
    /// </summary>
    /// <returns>The body of each array under its name.</returns>
    internal string ToSource()
    {
        StringBuilder source = new();
        Write(source, nameof(JqParserTables.ActionRowOfState), ActionRowOfState.Chunk(20));
        Write(source, nameof(JqParserTables.ActionRows), ActionRows);
        Write(source, nameof(JqParserTables.GotoRowOfState), GotoRowOfState.Chunk(20));
        Write(source, nameof(JqParserTables.GotoRows), GotoRows);
        Write(source, nameof(JqParserTables.RuleLeft), RuleLeft.Chunk(20));
        Write(source, nameof(JqParserTables.RuleLength), RuleLength.Chunk(20));
        return source.ToString();
    }

    private static void Write(StringBuilder source, string name, IEnumerable<short[]> lines)
    {
        source.Append(name).Append('\n');
        foreach (short[] line in lines)
        {
            source.Append("        ").AppendJoin(", ", line.Select(number => number.ToString(CultureInfo.InvariantCulture))).Append(",\n");
        }
    }

    private static (short[] RowOfState, List<short[]> Rows) Share(List<short[]> rowPerState)
    {
        List<short[]> rows = [];
        Dictionary<string, short> startOfRow = new(StringComparer.Ordinal);
        List<short> rowOfState = [];
        short end = 0;
        foreach (short[] row in rowPerState)
        {
            string key = string.Join(' ', row);
            if (!startOfRow.TryGetValue(key, out short start))
            {
                start = end;
                startOfRow.Add(key, start);
                rows.Add(row);
                end = checked((short)(end + row.Length));
            }

            rowOfState.Add(start);
        }

        return ([.. rowOfState], rows);
    }

    private short[] GotoRow(int state)
    {
        KeyValuePair<int, int>[] gotos = [.. automaton.Transitions[state].Where(transition => transition.Key >= grammar.TerminalCount)];
        return [(short)gotos.Length, .. gotos.SelectMany(transition => new[] { (short)transition.Key, (short)transition.Value })];
    }

    private short[] ActionRow(int state)
    {
        SortedDictionary<int, short> actions = [];
        foreach ((int symbol, int target) in automaton.Transitions[state].Where(transition => transition.Key < grammar.TerminalCount))
        {
            actions.Add(symbol, (short)target);
        }

        foreach ((int rule, UInt128 lookaheads) in automaton.ReductionsOf(state))
        {
            for (int terminal = 0; terminal < grammar.TerminalCount; terminal++)
            {
                if ((lookaheads >> terminal & 1) != 0)
                {
                    actions[terminal] = Settle(actions, terminal, rule);
                }
            }
        }

        short usual = UsualReduction(actions);
        KeyValuePair<int, short>[] others = [.. actions.Where(action => usual == JqParserTables.Error || action.Value != usual)];
        return [usual, (short)others.Length, .. others.SelectMany(action => new[] { (short)action.Key, action.Value })];
    }

    /// <summary>Chooses between reducing a rule and what the state already does before a terminal, by their precedences.</summary>
    private short Settle(SortedDictionary<int, short> actions, int terminal, int rule)
    {
        short reduce = rule == automaton.StartRule ? JqParserTables.Accept : (short)(-1 - rule);
        if (!actions.TryGetValue(terminal, out short shift))
        {
            return reduce;
        }

        GrammarPrecedence? ofRule = rule == automaton.StartRule ? null : grammar.Rules[rule].Precedence;
        GrammarPrecedence? ofTerminal = grammar.PrecedenceOf(terminal);
        if (shift <= 0 || ofRule is null || ofTerminal is null)
        {
            throw new InvalidOperationException($"Rule {rule} conflicts before terminal {terminal}.");
        }

        return ofRule.Level != ofTerminal.Level
            ? ofRule.Level > ofTerminal.Level ? reduce : shift
            : ofTerminal.Associativity switch
            {
                "left" => reduce,
                "right" => shift,
                "nonassoc" => JqParserTables.Error,
                _ => throw new InvalidOperationException($"Rule {rule} ties with terminal {terminal}."),
            };
    }

    /// <summary>
    /// Finds the reduction a state makes before the most terminals, which it then makes before every terminal without an
    /// action of its own; none in a state that takes the <c>error</c> terminal, which must notice the error itself.
    /// </summary>
    private static short UsualReduction(SortedDictionary<int, short> actions) =>
        actions.ContainsKey(JqTerminals.Error)
            ? JqParserTables.Error
            : actions.Values.Where(action => action < 0).GroupBy(action => action).OrderByDescending(group => group.Count()).ThenByDescending(group => group.Key).Select(group => group.Key).FirstOrDefault(JqParserTables.Error);
}
