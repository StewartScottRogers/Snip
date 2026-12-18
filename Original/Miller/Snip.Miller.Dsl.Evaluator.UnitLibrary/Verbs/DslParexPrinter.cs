using System.Text;

namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>
/// Prints a syntax tree as <c>mlr put -d</c> and <c>-D</c> print it (measured from mlr 6.24.0): a
/// leaf is its token text; a node whose children are all leaves is <c>(text child child)</c> on one
/// line; any other node opens <c>(text</c>, puts each child on its own line four spaces deeper, and
/// closes with <c>)</c>. <c>-D</c> puts everything on one line.
/// </summary>
internal static class DslParexPrinter
{
    /// <summary>Prints the tree over several lines, each ending in a newline.</summary>
    /// <param name="root">The tree.</param>
    /// <returns>The text.</returns>
    public static string MultiLine(DslNode root)
    {
        StringBuilder text = new();
        AppendMultiLine(text, root, 0);
        return text.ToString();
    }

    /// <summary>Prints the tree on one line, ending in a newline.</summary>
    /// <param name="root">The tree.</param>
    /// <returns>The text.</returns>
    public static string OneLine(DslNode root) => OneLineOf(root) + "\n";

    private static string OneLineOf(DslNode node) =>
        node.Children.Count == 0 ? node.TokenText : "(" + node.TokenText + " " + string.Join(' ', node.Children.Select(OneLineOf)) + ")";

    private static void AppendMultiLine(StringBuilder text, DslNode node, int depth)
    {
        text.Append(' ', depth * 4);
        if (node.Children.All(child => child.Children.Count == 0))
        {
            text.Append(OneLineOf(node)).Append('\n');
            return;
        }

        text.Append('(').Append(node.TokenText).Append('\n');
        foreach (DslNode child in node.Children)
        {
            AppendMultiLine(text, child, depth + 1);
        }

        text.Append(' ', depth * 4).Append(")\n");
    }
}
