using System.Text;

namespace Snip.RustRegex.Structure;

/// <summary>Works out the size of a choice between texts, which the regex crate keeps as a tree that shares what they start with or, for the automaton that reads backward, end with.</summary>
internal static class LiteralTrie
{
    private const int StateSize = 32;
    private const int ByteRangeSize = 8;
    private const int UnionChoiceSize = 4;

    /// <summary>The tree's size in bytes.</summary>
    /// <param name="literals">The texts, each a <see cref="RustLiteral"/>.</param>
    /// <param name="isBackward">Whether the texts are read from their ends.</param>
    public static double Measure(IReadOnlyList<RustNode> literals, bool isBackward)
    {
        byte[][] texts = Sort(literals, isBackward);

        // How many branches leave each node on the way to the text last added.
        int[] branches = new int[texts.Max(text => text.Length) + 1];
        double size = StateSize;
        byte[] before = [];
        foreach (byte[] text in texts)
        {
            int shared = before.AsSpan().CommonPrefixLength(text);
            size += Close(branches, shared + 1, before.Length);
            if (shared < text.Length)
            {
                branches[shared]++;
                branches.AsSpan((shared + 1)..text.Length).Fill(1);
                size += shared == before.Length && shared > 0 ? UnionChoiceSize : 0;
            }

            before = text;
        }

        return size + Close(branches, 0, before.Length);
    }

    private static byte[][] Sort(IReadOnlyList<RustNode> literals, bool isBackward)
    {
        byte[][] texts = [.. literals.Cast<RustLiteral>().Select(literal => Encoding.UTF8.GetBytes(literal.Text))];
        if (isBackward)
        {
            Array.ForEach(texts, Array.Reverse);
        }

        Array.Sort(texts, (left, right) => left.AsSpan().SequenceCompareTo(right));
        return texts;
    }

    /// <summary>The size of the nodes from one depth up to another, which get no more branches. The last one ends a text and has none.</summary>
    private static double Close(int[] branches, int from, int end)
    {
        double size = 0;
        for (int depth = from; depth < end; depth++)
        {
            size += StateSize + UnionChoiceSize + StateSize + (branches[depth] == 1 ? 0 : ByteRangeSize * branches[depth]);
        }

        return size;
    }
}
