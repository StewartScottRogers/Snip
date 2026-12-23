using System.Text;

namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// Prints a Miller DSL syntax tree as <c>mlr put -v</c> prints its AST: one line per node,
/// <c>"text" [tt:token type] [nt:node type]</c>, indented four spaces per level.
/// </summary>
public static class DslSyntaxTreePrinter
{
    /// <summary>Prints <paramref name="root"/> and its descendants, each line ending in a newline.</summary>
    /// <param name="root">The tree to print.</param>
    /// <returns>The printed tree.</returns>
    public static string Print(DslNode root)
    {
        ArgumentNullException.ThrowIfNull(root);
        StringBuilder text = new();
        AppendNode(text, root, 0);
        return text.ToString();
    }

    private static void AppendNode(StringBuilder text, DslNode node, int depth)
    {
        text.Append(' ', depth * 4)
            .Append('"').Append(node.TokenText).Append("\" [tt:")
            .Append(node.TokenType).Append("] [nt:")
            .Append(node.NodeType).Append("]\n");
        foreach (DslNode child in node.Children)
        {
            DslCallStack.Run((Text: text, Child: child, Depth: depth + 1), static step => AppendNode(step.Text, step.Child, step.Depth));
        }
    }
}
