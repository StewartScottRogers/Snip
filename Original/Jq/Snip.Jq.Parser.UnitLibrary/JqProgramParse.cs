using Snip.Jq.Lexer;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Parser;

/// <summary>
/// One parse of a jq program: a shift-reduce parser over <see cref="JqParserTables"/> that keeps its stack on the heap
/// and, as jq does, goes on after a syntax error to report the ones that follow.
/// </summary>
internal sealed class JqProgramParse
{
    /// <summary>The stack depth at which jq gives a program up.</summary>
    private const int DepthLimit = 10000;

    /// <summary>The number of tokens to read after a syntax error before another one is reported.</summary>
    private const int QuietTokens = 3;

    /// <summary>The most tokens a syntax error lists as expected; where more could follow it lists none.</summary>
    private const int MostExpectedTokens = 4;

    private readonly IReadOnlyList<JqToken> tokens;
    private readonly byte[] source;
    private readonly List<JqSyntaxError> errors = [];
    private readonly List<int> states = [];
    private readonly List<object?> values = [];
    private readonly List<(int Start, int End)> spans = [];

    /// <summary>The number of tokens taken from the lexer; the last of them is the next token or the one just read.</summary>
    private int taken;

    /// <summary>Whether the last token taken still waits to be read.</summary>
    private bool waiting;

    private int quietTokensLeft;
    private bool finished;
    private JqProgram? program;

    /// <summary>
    /// Initializes a new instance of the <see cref="JqProgramParse"/> class.
    /// </summary>
    /// <param name="tokens">The program's tokens, ending with <see cref="JqTokenKind.EndOfFile"/>.</param>
    /// <param name="source">The program's UTF-8 bytes.</param>
    internal JqProgramParse(IReadOnlyList<JqToken> tokens, byte[] source)
    {
        this.tokens = tokens;
        this.source = source;
    }

    private int State => states[^1];

    private JqToken LastTaken => tokens[taken - 1];

    /// <summary>
    /// Parses the program.
    /// </summary>
    /// <returns>Its tree, or its errors.</returns>
    internal JqParseResult Run()
    {
        Push(0, null, (0, 0));
        while (!finished)
        {
            Perform(NextAction());
        }

        return new JqParseResult(source, errors.Count == 0 ? program : null, errors);
    }

    /// <summary>
    /// Reports an error; the parse goes on.
    /// </summary>
    /// <param name="start">The byte offset where the error's span starts.</param>
    /// <param name="end">The byte offset just past it.</param>
    /// <param name="message">The message.</param>
    internal void Fail(int start, int end, string message) => errors.Add(new JqSyntaxError(message, start, end));

    /// <summary>
    /// Gets the 1-based line a byte offset is on.
    /// </summary>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The line number.</returns>
    internal int LineOf(int offset) => 1 + source.AsSpan(0, offset).Count((byte)'\n');

    /// <summary>Decides the next action, taking the next token only when the state's action depends on it.</summary>
    private short NextAction()
    {
        if (JqParserTables.ListedActions(State).IsEmpty)
        {
            return JqParserTables.UsualAction(State);
        }

        TakeToken();
        return JqParserTables.ActionOf(State, JqTerminals.SymbolOf(LastTaken.Kind));
    }

    private void TakeToken()
    {
        if (waiting)
        {
            return;
        }

        taken++;
        waiting = true;
        if (LastTaken.EscapeError is string message)
        {
            Fail(LastTaken.Start, LastTaken.End, message);
        }
    }

    private void Perform(short action)
    {
        switch (action)
        {
            case JqParserTables.Accept:
                program = (JqProgram?)values[^1];
                finished = true;
                break;
            case JqParserTables.Error:
                RecoverFromSyntaxError();
                break;
            case > 0:
                ReadToken(action);
                break;
            default:
                Reduce(-1 - action);
                break;
        }
    }

    private void ReadToken(int nextState)
    {
        waiting = false;
        quietTokensLeft = Math.Max(0, quietTokensLeft - 1);
        Push(nextState, LastTaken.Value ?? LastTaken.Text, (LastTaken.Start, LastTaken.End));
    }

    private void Reduce(int rule)
    {
        int length = JqParserTables.RuleLength[rule];
        int first = states.Count - length;
        int end = spans[^1].End;
        (int Start, int End) span = (length == 0 ? end : spans[first].Start, end);
        object? value = JqGrammarActions.Reduce(rule, new JqReduction(this, values, spans, first, span));
        Pop(length);
        Push(JqParserTables.StateAfter(State, JqParserTables.RuleLeft[rule]), value, span);
    }

    private void Push(int state, object? value, (int Start, int End) span)
    {
        states.Add(state);
        values.Add(value);
        spans.Add(span);
        if (states.Count == DepthLimit)
        {
            Fail(LastTaken.Start, LastTaken.End, "memory exhausted");
            finished = true;
        }
    }

    private void Pop(int count)
    {
        int left = states.Count - count;
        states.RemoveRange(left, count);
        values.RemoveRange(left, count);
        spans.RemoveRange(left, count);
    }

    /// <summary>
    /// Goes on after a token no rule allows: reports it unless an error was reported just before, drops it when it is
    /// the token the last recovery already stopped at, then gives up what was read back to a state with a rule for a
    /// mistake, and puts the grammar's <c>error</c> symbol in its place.
    /// </summary>
    private void RecoverFromSyntaxError()
    {
        JqToken unexpected = LastTaken;
        if (quietTokensLeft == 0)
        {
            Fail(unexpected.Start, unexpected.End, $"syntax error, unexpected {NameOf(unexpected)}{DescribeExpected()}");
        }
        else if (quietTokensLeft == QuietTokens)
        {
            waiting = false;
            finished = unexpected.Kind == JqTokenKind.EndOfFile;
        }

        if (!finished)
        {
            ReplaceWithError(unexpected);
        }
    }

    private void ReplaceWithError(JqToken unexpected)
    {
        int start = unexpected.Start;
        short next = JqParserTables.ActionOf(State, JqTerminals.Error);
        while (next <= 0 && states.Count > 1)
        {
            start = spans[^1].Start;
            Pop(1);
            next = JqParserTables.ActionOf(State, JqTerminals.Error);
        }

        if (next <= 0)
        {
            finished = true;
            return;
        }

        quietTokensLeft = QuietTokens;
        Push(next, null, (start, unexpected.End));
    }

    private string DescribeExpected()
    {
        List<string> names = ExpectedTerminals();
        return names.Count is 0 or > MostExpectedTokens ? string.Empty : $", expecting {string.Join(" or ", names)}";
    }

    private List<string> ExpectedTerminals()
    {
        ReadOnlySpan<short> listed = JqParserTables.ListedActions(State);
        List<string> names = [];
        for (int index = 0; index < listed.Length; index += 2)
        {
            if (listed[index] != JqTerminals.Error && listed[index + 1] != JqParserTables.Error)
            {
                names.Add(JqTerminals.NameOf(listed[index]));
            }
        }

        return names;
    }

    private static string NameOf(JqToken token) => JqTerminals.NameOf(JqTerminals.SymbolOf(token.Kind));
}
