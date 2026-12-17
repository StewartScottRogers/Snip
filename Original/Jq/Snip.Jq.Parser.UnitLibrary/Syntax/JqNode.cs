namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// A node of a parsed jq program's syntax tree.
/// </summary>
public abstract record JqNode
{
    /// <summary>
    /// Gets the byte offset in the program where the grammar rule that built the node starts.
    /// </summary>
    public int Start { get; private set; }

    /// <summary>
    /// Gets the byte offset in the program just past the end of that rule.
    /// </summary>
    public int End { get; private set; }

    /// <summary>
    /// Gets the kind of value the node always gives when jq's parser treats it as a constant (<c>block_is_const</c>):
    /// <c>number</c>, <c>boolean</c>, <c>null</c>, <c>string</c>, <c>array</c> or <c>object</c>; otherwise <see langword="null"/>.
    /// </summary>
    internal virtual string? ConstantKind => null;

    /// <summary>
    /// Renders the node as an S-expression: the form the parser's tests pin.
    /// </summary>
    /// <returns>The node and its children as an S-expression.</returns>
    public abstract override string ToString();

    /// <summary>
    /// Records the byte span of the rule that built the node.
    /// </summary>
    /// <param name="start">The byte offset where the rule starts.</param>
    /// <param name="end">The byte offset just past the rule's end.</param>
    /// <returns>This node.</returns>
    internal JqNode Spanning(int start, int end)
    {
        Start = start;
        End = end;
        return this;
    }
}
