using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Parser;

/// <summary>
/// One reduction's view of the parser stack: the semantic values and spans of the rule's right-hand side
/// (bison's <c>$n</c> and <c>@n</c>) and of the whole rule (<c>@$</c>).
/// </summary>
internal sealed class JqReduction
{
    private readonly JqLalrDriver driver;
    private readonly List<object?> values;
    private readonly List<(int Start, int End)> spans;
    private readonly int first;

    /// <summary>
    /// Initializes a new instance of the <see cref="JqReduction"/> class.
    /// </summary>
    /// <param name="driver">The parser, which records errors.</param>
    /// <param name="values">The semantic value stack.</param>
    /// <param name="spans">The location stack.</param>
    /// <param name="first">The stack index of the rule's first right-hand symbol.</param>
    /// <param name="span">The rule's span.</param>
    internal JqReduction(JqLalrDriver driver, List<object?> values, List<(int Start, int End)> spans, int first, (int Start, int End) span)
    {
        this.driver = driver;
        this.values = values;
        this.spans = spans;
        this.first = first;
        Start = span.Start;
        End = span.End;
    }

    /// <summary>Gets the byte offset where the rule starts (<c>@$.start</c>).</summary>
    internal int Start { get; }

    /// <summary>Gets the byte offset just past the rule's end (<c>@$.end</c>).</summary>
    internal int End { get; }

    /// <summary>
    /// Gets the semantic value of a right-hand symbol as a node.
    /// </summary>
    /// <param name="position">The symbol's 1-based position (<c>$n</c>).</param>
    /// <returns>The node.</returns>
    internal JqNode Node(int position) => (JqNode)values[first + position - 1]!;

    /// <summary>
    /// Gets the semantic value of a right-hand symbol as a token's text or a nonterminal's string.
    /// </summary>
    /// <param name="position">The symbol's 1-based position.</param>
    /// <returns>The text.</returns>
    internal string Text(int position) => (string)values[first + position - 1]!;

    /// <summary>
    /// Gets the semantic value of a right-hand symbol.
    /// </summary>
    /// <typeparam name="T">The value's type.</typeparam>
    /// <param name="position">The symbol's 1-based position.</param>
    /// <returns>The value.</returns>
    internal T Value<T>(int position) => (T)values[first + position - 1]!;

    /// <summary>
    /// Gets the semantic value of a right-hand symbol that may be absent.
    /// </summary>
    /// <typeparam name="T">The value's type.</typeparam>
    /// <param name="position">The symbol's 1-based position.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    internal T? Optional<T>(int position)
        where T : class => (T?)values[first + position - 1];

    /// <summary>
    /// Gets the span of a right-hand symbol (<c>@n</c>).
    /// </summary>
    /// <param name="position">The symbol's 1-based position.</param>
    /// <returns>The span.</returns>
    internal (int Start, int End) SpanOf(int position) => spans[first + position - 1];

    /// <summary>
    /// Gives a node the rule's span.
    /// </summary>
    /// <param name="node">The node the rule built.</param>
    /// <returns>The node.</returns>
    internal JqNode At(JqNode node) => node.Spanning(Start, End);

    /// <summary>
    /// Reports an error over the rule's span (<c>FAIL(@$, message)</c>).
    /// </summary>
    /// <param name="message">The message.</param>
    internal void Fail(string message) => driver.Fail(Start, End, message);

    /// <summary>
    /// Reports an error over a right-hand symbol's span (<c>FAIL(@n, message)</c>).
    /// </summary>
    /// <param name="position">The symbol's 1-based position.</param>
    /// <param name="message">The message.</param>
    internal void Fail(int position, string message)
    {
        (int start, int end) = SpanOf(position);
        driver.Fail(start, end, message);
    }

    /// <summary>
    /// Gets the 1-based line the rule starts on.
    /// </summary>
    /// <returns>The line number.</returns>
    internal int Line() => driver.LineOf(Start);
}
