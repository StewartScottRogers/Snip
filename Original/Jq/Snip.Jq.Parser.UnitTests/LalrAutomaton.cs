namespace Snip.Jq.Parser.UnitTests;

/// <summary>
/// The LALR(1) automaton of a grammar, built as compiler textbooks describe: the LR(0) states, then the lookaheads of
/// each state's kernel items, passed along the transitions until none grows.
/// </summary>
internal sealed class LalrAutomaton
{
    private readonly Grammar grammar;
    private readonly GrammarRule startRule;
    private readonly bool[] nullable;
    private readonly UInt128[] first;
    private readonly Dictionary<string, int> stateOfKernel = new(StringComparer.Ordinal);
    private readonly List<Dictionary<Item, UInt128>> kernels = [];

    /// <summary>
    /// Builds the automaton.
    /// </summary>
    /// <param name="grammar">The grammar; it has at most 128 terminals, and terminal 0 ends the input.</param>
    internal LalrAutomaton(Grammar grammar)
    {
        this.grammar = grammar;
        startRule = new GrammarRule(-1, [grammar.Rules[0].Left], null);
        nullable = new bool[grammar.SymbolCount];
        first = new UInt128[grammar.SymbolCount];
        FindFirstTerminals();
        StateOf([new Item(StartRule, 0)]);
        kernels[0][new Item(StartRule, 0)] = 1;
        for (int state = 0; state < kernels.Count; state++)
        {
            Transitions.Add(FindTransitions(state));
        }

        SpreadLookaheads();
    }

    /// <summary>Gets the number of the rule added to the grammar: the start symbol alone, which accepts the input.</summary>
    internal int StartRule => grammar.Rules.Count;

    /// <summary>Gets each state's transitions: the state each symbol leads to, by symbol.</summary>
    internal List<SortedDictionary<int, int>> Transitions { get; } = [];

    /// <summary>
    /// Gets the rules a state can reduce.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <returns>Each rule with the terminals it can be reduced before, one bit a terminal, in rule order.</returns>
    internal (int Rule, UInt128 Lookaheads)[] ReductionsOf(int state) =>
        [.. Close(kernels[state]).Where(item => item.Key.Position == RuleOf(item.Key).Right.Length).OrderBy(item => item.Key.Rule).Select(item => (item.Key.Rule, item.Value))];

    private GrammarRule RuleOf(Item item) => item.Rule == StartRule ? startRule : grammar.Rules[item.Rule];

    private void FindFirstTerminals()
    {
        for (int terminal = 0; terminal < grammar.TerminalCount; terminal++)
        {
            first[terminal] = UInt128.One << terminal;
        }

        bool grew = true;
        while (grew)
        {
            grew = false;
            foreach (GrammarRule rule in grammar.Rules)
            {
                (UInt128 terminals, bool empty) = FirstOf(rule.Right);
                grew |= (terminals & ~first[rule.Left]) != 0 || (empty && !nullable[rule.Left]);
                first[rule.Left] |= terminals;
                nullable[rule.Left] |= empty;
            }
        }
    }

    private (UInt128 Terminals, bool Nullable) FirstOf(ReadOnlySpan<int> sequence)
    {
        UInt128 terminals = 0;
        foreach (int symbol in sequence)
        {
            terminals |= first[symbol];
            if (!nullable[symbol])
            {
                return (terminals, false);
            }
        }

        return (terminals, true);
    }

    private int StateOf(Item[] kernel)
    {
        string key = string.Join(' ', kernel.OrderBy(item => item.Rule).ThenBy(item => item.Position));
        if (!stateOfKernel.TryGetValue(key, out int state))
        {
            state = kernels.Count;
            stateOfKernel.Add(key, state);
            kernels.Add(kernel.ToDictionary(item => item, _ => UInt128.Zero));
        }

        return state;
    }

    private SortedDictionary<int, int> FindTransitions(int state)
    {
        SortedDictionary<int, int> transitions = [];
        foreach (IGrouping<int, Item> group in ItemsBySymbol(Close(kernels[state]).Keys).OrderBy(group => group.Key))
        {
            transitions.Add(group.Key, StateOf([.. group.Select(item => item with { Position = item.Position + 1 })]));
        }

        return transitions;
    }

    private IEnumerable<IGrouping<int, Item>> ItemsBySymbol(IEnumerable<Item> items) =>
        items.Where(item => item.Position < RuleOf(item).Right.Length).GroupBy(item => RuleOf(item).Right[item.Position]);

    /// <summary>Adds the items that can start wherever an item expects a nonterminal, with their lookaheads.</summary>
    private Dictionary<Item, UInt128> Close(Dictionary<Item, UInt128> kernel)
    {
        Dictionary<Item, UInt128> closure = new(kernel);
        Queue<Item> grown = new(kernel.Keys);
        while (grown.TryDequeue(out Item item))
        {
            int[] right = RuleOf(item).Right;
            if (item.Position == right.Length || right[item.Position] < grammar.TerminalCount)
            {
                continue;
            }

            (UInt128 lookaheads, bool empty) = FirstOf(right.AsSpan(item.Position + 1));
            lookaheads |= empty ? closure[item] : 0;
            for (int rule = 0; rule < grammar.Rules.Count; rule++)
            {
                if (grammar.Rules[rule].Left == right[item.Position] && Add(closure, new Item(rule, 0), lookaheads))
                {
                    grown.Enqueue(new Item(rule, 0));
                }
            }
        }

        return closure;
    }

    /// <summary>Adds an item or widens its lookaheads, and says whether that changed anything.</summary>
    private static bool Add(Dictionary<Item, UInt128> items, Item item, UInt128 lookaheads)
    {
        bool known = items.TryGetValue(item, out UInt128 existing);
        items[item] = existing | lookaheads;
        return !known || (lookaheads & ~existing) != 0;
    }

    private void SpreadLookaheads()
    {
        Queue<int> grown = new(Enumerable.Range(0, kernels.Count));
        while (grown.TryDequeue(out int state))
        {
            foreach ((Item item, UInt128 lookaheads) in Close(kernels[state]))
            {
                int[] right = RuleOf(item).Right;
                if (item.Position == right.Length)
                {
                    continue;
                }

                int target = Transitions[state][right[item.Position]];
                if (Add(kernels[target], item with { Position = item.Position + 1 }, lookaheads) && !grown.Contains(target))
                {
                    grown.Enqueue(target);
                }
            }
        }
    }

    /// <summary>A rule with the number of its symbols already read.</summary>
    private readonly record struct Item(int Rule, int Position);
}
