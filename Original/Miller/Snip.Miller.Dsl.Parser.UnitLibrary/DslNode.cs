namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// One node of a Miller DSL syntax tree, shaped as Miller 6.24.0's own AST: the node type, the
/// token the node was built from, and the child nodes in order.
/// </summary>
public sealed class DslNode
{
    /// <summary>Creates a node.</summary>
    /// <param name="nodeType">Miller's node type, such as <c>Assignment</c> or <c>Operator</c>.</param>
    /// <param name="tokenType">Miller's token type of the node's token, such as <c>op_plus</c>.</param>
    /// <param name="tokenText">The source text of the node's token.</param>
    /// <param name="children">The child nodes, in order.</param>
    public DslNode(string nodeType, string tokenType, string tokenText, IReadOnlyList<DslNode> children)
    {
        ArgumentNullException.ThrowIfNull(nodeType);
        ArgumentNullException.ThrowIfNull(tokenType);
        ArgumentNullException.ThrowIfNull(tokenText);
        ArgumentNullException.ThrowIfNull(children);
        NodeType = nodeType;
        TokenType = tokenType;
        TokenText = tokenText;
        Children = children;
    }

    /// <summary>Miller's node type, such as <c>Assignment</c>, <c>Operator</c> or <c>DirectFieldValue</c>.</summary>
    public string NodeType { get; }

    /// <summary>Miller's token type of the node's token, such as <c>equals</c> or <c>field_name</c>.</summary>
    public string TokenType { get; }

    /// <summary>The source text of the node's token, such as <c>$x</c> or <c>"abc"</c> (quotes kept).</summary>
    public string TokenText { get; }

    /// <summary>The child nodes, in order.</summary>
    public IReadOnlyList<DslNode> Children { get; }
}
