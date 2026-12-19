namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// One node of a Miller DSL syntax tree, shaped as Miller 6.24.0's own AST: the node type, the
/// token the node was built from and where that token starts, and the child nodes in order.
/// </summary>
public sealed class DslNode
{
    /// <summary>Creates a node whose token Miller makes up rather than reads (such as <c>block</c> or <c>[]</c>), placed as Miller places those: line 1, column 1.</summary>
    /// <param name="nodeType">Miller's node type, such as <c>Assignment</c> or <c>Operator</c>.</param>
    /// <param name="tokenType">Miller's token type of the node's token, such as <c>op_plus</c>.</param>
    /// <param name="tokenText">The source text of the node's token.</param>
    /// <param name="children">The child nodes, in order.</param>
    public DslNode(string nodeType, string tokenType, string tokenText, IReadOnlyList<DslNode> children)
        : this(nodeType, tokenType, tokenText, children, 1, 1)
    {
    }

    /// <summary>Creates a node whose token starts at <paramref name="line"/> and <paramref name="column"/>.</summary>
    /// <param name="nodeType">Miller's node type, such as <c>Assignment</c> or <c>Operator</c>.</param>
    /// <param name="tokenType">Miller's token type of the node's token, such as <c>op_plus</c>.</param>
    /// <param name="tokenText">The source text of the node's token.</param>
    /// <param name="children">The child nodes, in order.</param>
    /// <param name="line">The line the node's token starts on, from 1.</param>
    /// <param name="column">The column the node's token starts at, from 1, counted in UTF-8 bytes.</param>
    public DslNode(string nodeType, string tokenType, string tokenText, IReadOnlyList<DslNode> children, int line, int column)
    {
        ArgumentNullException.ThrowIfNull(nodeType);
        ArgumentNullException.ThrowIfNull(tokenType);
        ArgumentNullException.ThrowIfNull(tokenText);
        ArgumentNullException.ThrowIfNull(children);
        NodeType = nodeType;
        TokenType = tokenType;
        TokenText = tokenText;
        Children = children;
        Line = line;
        Column = column;
    }

    /// <summary>Miller's node type, such as <c>Assignment</c>, <c>Operator</c> or <c>DirectFieldValue</c>.</summary>
    public string NodeType { get; }

    /// <summary>Miller's token type of the node's token, such as <c>equals</c> or <c>field_name</c>.</summary>
    public string TokenType { get; }

    /// <summary>The source text of the node's token, such as <c>$x</c> or <c>"abc"</c> (quotes kept).</summary>
    public string TokenText { get; }

    /// <summary>The child nodes, in order.</summary>
    public IReadOnlyList<DslNode> Children { get; }

    /// <summary>The line the node's token starts on, from 1, as mlr's <c>at DSL expression line L column C</c> gives it.</summary>
    public int Line { get; }

    /// <summary>The column the node's token starts at, from 1, counted in UTF-8 bytes as mlr counts it.</summary>
    public int Column { get; }
}
