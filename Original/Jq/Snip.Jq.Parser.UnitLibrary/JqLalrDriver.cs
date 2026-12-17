using Snip.Jq.Lexer;
using Snip.Jq.Parser.Syntax;
using static Snip.Jq.Parser.JqParserTables;

namespace Snip.Jq.Parser;

/// <summary>
/// bison's LALR(1) skeleton (<c>yacc.c</c>, as generated into jq-1.8.2's <c>src/parser.c</c>), run over
/// <see cref="JqParserTables"/>: shifts, default reductions, verbose syntax errors and error recovery as jq's parser does.
/// </summary>
internal sealed class JqLalrDriver
{
    /// <summary>bison's YYMAXDEPTH: the deepest the state stack may grow.</summary>
    internal const int MaximumDepth = 10000;

    private const int NoLookahead = -2;
    private const int MaximumExpected = 4;
    private const int ErrorStatusAfterError = 3;

    private readonly IReadOnlyList<JqToken> tokens;
    private readonly byte[] source;
    private readonly List<int> states = [0];
    private readonly List<object?> values = [null];
    private readonly List<(int Start, int End)> spans = [(1, 1)];
    private readonly List<JqSyntaxError> errors = [];
    private int nextToken;
    private int state;
    private int rule;
    private int lookahead = NoLookahead;
    private object? lookaheadValue;
    private (int Start, int End) lookaheadSpan = (1, 1);
    private int errorStatus;
    private (int Start, int End) errorRangeStart;

    /// <summary>
    /// Initializes a new instance of the <see cref="JqLalrDriver"/> class.
    /// </summary>
    /// <param name="tokens">The program's tokens, ending in <see cref="JqTokenKind.EndOfFile"/>.</param>
    /// <param name="source">The program's UTF-8 bytes.</param>
    internal JqLalrDriver(IReadOnlyList<JqToken> tokens, byte[] source)
    {
        this.tokens = tokens;
        this.source = source;
    }

    private enum Step
    {
        SetState,
        Backup,
        Default,
        Reduce,
        ErrorDetected,
        Recover,
        Accept,
        Abort,
    }

    /// <summary>
    /// Parses the tokens.
    /// </summary>
    /// <returns>The syntax tree, or the errors.</returns>
    internal JqParseResult Run()
    {
        Step step = Step.SetState;
        while (step is not (Step.Accept or Step.Abort))
        {
            step = Take(step);
        }

        JqProgram? program = step == Step.Accept && errors.Count == 0 ? (JqProgram?)values[1] : null;
        return new JqParseResult(source, program, errors);
    }

    /// <summary>
    /// Records an error a grammar action reports (jq's <c>FAIL</c>), which does not stop the parse.
    /// </summary>
    /// <param name="start">The byte offset where the underlined span starts.</param>
    /// <param name="end">The byte offset just past it.</param>
    /// <param name="message">The message.</param>
    internal void Fail(int start, int end, string message) => errors.Add(new JqSyntaxError(message, start, end));

    /// <summary>
    /// Gets the 1-based line a byte offset is on, as <c>$__loc__</c> reports it.
    /// </summary>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The line number.</returns>
    internal int LineOf(int offset) => 1 + source.AsSpan(0, Math.Min(offset, source.Length)).Count((byte)'\n');

    private Step Take(Step step) => step switch
    {
        Step.SetState => SetState(),
        Step.Backup => Backup(),
        Step.Default => Default(),
        Step.Reduce => Reduce(),
        Step.ErrorDetected => ErrorDetected(),
        _ => Recover(),
    };

    private Step SetState()
    {
        if (states.Count >= MaximumDepth)
        {
            Fail(lookaheadSpan.Start, lookaheadSpan.End, "memory exhausted");
            return Step.Abort;
        }

        return state == FinalState ? Step.Accept : Step.Backup;
    }

    private static bool IsEntryFor(int index, int owner) => (uint)index < (uint)Check.Length && Check[index] == owner;

    private Step Backup()
    {
        if (ActionBase[state] == DefaultActionBase)
        {
            return Step.Default;
        }

        if (lookahead == NoLookahead)
        {
            ReadToken();
        }

        int index = ActionBase[state] + lookahead;
        return IsEntryFor(index, lookahead) ? TakeAction(Table[index]) : Step.Default;
    }

    private Step TakeAction(int action)
    {
        if (action <= 0)
        {
            rule = -action;
            return action == ErrorAction ? Step.ErrorDetected : Step.Reduce;
        }

        errorStatus = Math.Max(0, errorStatus - 1);
        state = action;
        Push(action, lookaheadValue, lookaheadSpan);
        lookahead = NoLookahead;
        return Step.SetState;
    }

    private void ReadToken()
    {
        JqToken token = tokens[Math.Min(nextToken, tokens.Count - 1)];
        nextToken++;
        lookahead = JqTerminals.SymbolOf(token.Kind);
        lookaheadSpan = (token.Start, token.End);
        lookaheadValue = token.Value ?? token.Text;
        if (token.EscapeError is not null)
        {
            Fail(token.Start, token.End, token.EscapeError);
        }
    }

    private Step Default()
    {
        rule = DefaultReduction[state];
        return rule == 0 ? Step.ErrorDetected : Step.Reduce;
    }

    private Step Reduce()
    {
        int length = RuleLength[rule];
        int first = values.Count - length;
        (int Start, int End) span = length > 0 ? (spans[first].Start, spans[^1].End) : (spans[^1].End, spans[^1].End);
        errorRangeStart = span;
        JqReduction reduction = new(this, values, spans, first, span);
        object? value = JqGrammarActions.Reduce(rule, reduction);
        Pop(length);
        int nonterminal = RuleLeftSymbol[rule] - TerminalCount;
        int top = states[^1];
        int index = GotoBase[nonterminal] + top;
        state = IsEntryFor(index, top) ? Table[index] : DefaultGoto[nonterminal];
        Push(state, value, span);
        return Step.SetState;
    }

    private Step ErrorDetected()
    {
        if (errorStatus == 0)
        {
            Fail(lookaheadSpan.Start, lookaheadSpan.End, SyntaxErrorMessage());
        }

        errorRangeStart = lookaheadSpan;
        if (errorStatus == ErrorStatusAfterError && lookahead == JqTerminals.EndOfFile)
        {
            return Step.Abort;
        }

        if (errorStatus == ErrorStatusAfterError)
        {
            lookahead = NoLookahead;
        }

        return Step.Recover;
    }

    private Step Recover()
    {
        errorStatus = ErrorStatusAfterError;
        int target;
        while ((target = ErrorShiftTarget()) == 0)
        {
            if (states.Count == 1)
            {
                return Step.Abort;
            }

            errorRangeStart = spans[^1];
            Pop(1);
            state = states[^1];
        }

        state = target;
        Push(target, null, (errorRangeStart.Start, lookaheadSpan.End));
        return Step.SetState;
    }

    private int ErrorShiftTarget()
    {
        int index = ActionBase[state] + JqTerminals.Error;
        bool shifts = ActionBase[state] != DefaultActionBase && IsEntryFor(index, JqTerminals.Error);
        return shifts && Table[index] > 0 ? Table[index] : 0;
    }

    /// <remarks>
    /// bison writes a bare <c>syntax error</c> when it detects an error before reading a lookahead; jq's tables have no
    /// state that does so, and a later error with no lookahead comes while error recovery keeps messages quiet.
    /// </remarks>
    private string SyntaxErrorMessage()
    {
        List<int> expected = ExpectedTerminals();
        string message = "syntax error, unexpected " + JqTerminals.NameOf(lookahead);
        return expected.Count == 0
            ? message
            : message + ", expecting " + string.Join(" or ", expected.Select(JqTerminals.NameOf));
    }

    private List<int> ExpectedTerminals()
    {
        List<int> expected = [];
        int offset = ActionBase[state];
        for (int symbol = 0; symbol < TerminalCount; symbol++)
        {
            if (IsExpected(symbol, offset))
            {
                expected.Add(symbol);
            }
        }

        return expected.Count > MaximumExpected ? [] : expected;
    }

    private static bool IsExpected(int symbol, int offset) =>
        symbol != JqTerminals.Error && IsEntryFor(symbol + offset, symbol) && Table[symbol + offset] != ErrorAction;

    private void Push(int newState, object? value, (int Start, int End) span)
    {
        states.Add(newState);
        values.Add(value);
        spans.Add(span);
    }

    private void Pop(int count)
    {
        states.RemoveRange(states.Count - count, count);
        values.RemoveRange(values.Count - count, count);
        spans.RemoveRange(spans.Count - count, count);
    }
}
