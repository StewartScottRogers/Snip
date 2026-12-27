using System.Runtime.InteropServices;

namespace Snip.Ripgrep.Matcher.PlainTexts;

/// <summary>
/// An Aho-Corasick automaton of texts written backward. Read against a text from its end to its start, it tells at each place which of the
/// texts that start there comes first in the list, in time linear in the text whatever the texts are (ADR-0456).
/// <para>Its nodes are numbered level by level, so those below a node lie side by side, and in the order of their characters.</para>
/// </summary>
internal sealed class BackwardTrie
{
    /// <summary>The node where nothing has been read.</summary>
    public const int Root = 0;

    /// <summary>What <see cref="FirstTextAt"/> gives where no text starts.</summary>
    public const int None = int.MaxValue;

    private const int NodesBetweenLooks = 4096;
    private const int PageBits = 16;
    private const int PageSize = 1 << PageBits;

    private readonly IReadOnlyList<string> texts;
    private readonly CancellationToken cancellation;

    // Of the nodes below the root, by their character.
    private readonly int[] belowRoot = new int[char.MaxValue + 1];

    // Pages are never copied, as one large array would be each time it grew.
    private readonly List<Node[]> pages = [];
    private int count = 1;

    /// <summary>Builds the automaton, in time and memory linear in the length of all texts together.</summary>
    /// <param name="texts">The texts, with fewer characters together than an <see langword="int"/> can count.</param>
    /// <param name="cancellation">Stops the building.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellation"/> was cancelled.</exception>
    public BackwardTrie(IReadOnlyList<string> texts, CancellationToken cancellation)
    {
        this.texts = texts;
        this.cancellation = cancellation;
        AddLevels();
    }

    /// <summary>The place in the list of the first text that starts where the reading has come to; <see cref="None"/> when none does.</summary>
    /// <param name="node">The node the reading has come to.</param>
    public int FirstTextAt(int node) => At(node).First;

    /// <summary>Reads one more character, the one before those read so far.</summary>
    /// <param name="node">The node the reading has come to.</param>
    /// <param name="character">The character.</param>
    /// <returns>The node it comes to.</returns>
    public int Read(int node, char character)
    {
        while (node != Root)
        {
            int next = FindBelow(node, character);
            if (next != Root)
            {
                return next;
            }

            node = At(node).Shorter;
        }

        return belowRoot[character];
    }

    /// <summary>The node for one more character; the root when there is none.</summary>
    private int FindBelow(int node, char character)
    {
        int low = At(node).Below;
        int end = At(node + 1).Below;
        int high = end;
        while (low < high)
        {
            int middle = low + ((high - low) / 2);
            (low, high) = At(middle).Character < character ? (middle + 1, high) : (low, middle);
        }

        return low < end && At(low).Character == character ? low : Root;
    }

    private void AddLevels()
    {
        int[] order = [.. Enumerable.Range(0, texts.Count)];
        char[] keys = new char[order.Length];

        // Where the texts of each node of the level start in the order; the last number is where those of the last node end.
        List<int> starts = [0, order.Length];
        int levelStart = Root;
        for (int depth = 0; levelStart < count; depth++)
        {
            int levelEnd = count;
            Reserve(count + starts[^1]);
            List<int> nextStarts = new(starts.Count) { 0 };
            for (int node = levelStart; node < levelEnd; node++)
            {
                if (node % NodesBetweenLooks == 0)
                {
                    cancellation.ThrowIfCancellationRequested();
                }

                Span<int> own = order.AsSpan(starts[node - levelStart]..starts[node - levelStart + 1]);
                int longer = EndTexts(node, own, depth);
                own[..longer].CopyTo(order.AsSpan(nextStarts[^1]));
                AddBelow(node, order, keys, nextStarts, longer, depth);
            }

            At(levelEnd).Below = count;
            starts = nextStarts;
            levelStart = levelEnd;
        }
    }

    /// <summary>Notes which text comes first at a node, and moves those that go on to the front.</summary>
    /// <returns>How many go on.</returns>
    private int EndTexts(int node, Span<int> own, int depth)
    {
        int best = node == Root ? None : At(At(node).Shorter).First;
        int longer = 0;
        foreach (int text in own)
        {
            if (texts[text].Length == depth)
            {
                best = Math.Min(best, text);
            }
            else
            {
                own[longer++] = text;
            }
        }

        At(node).First = best;
        return longer;
    }

    /// <summary>Adds a node for each different next character of the texts that go on.</summary>
    private void AddBelow(int node, int[] order, char[] keys, List<int> starts, int longer, int depth)
    {
        At(node).Below = count;
        int start = starts[^1];
        int end = start + longer;
        for (int place = start; place < end; place++)
        {
            string text = texts[order[place]];
            keys[place] = text[text.Length - 1 - depth];
        }

        if (longer > 1)
        {
            keys.AsSpan(start, longer).Sort(order.AsSpan(start, longer));
        }

        for (int place = start; place < end; place++)
        {
            if (place + 1 == end || keys[place + 1] != keys[place])
            {
                Add(node, keys[place]);
                starts.Add(place + 1);
            }
        }
    }

    private void Add(int above, char character)
    {
        At(count).Character = character;
        if (above == Root)
        {
            belowRoot[character] = count;
        }
        else
        {
            At(count).Shorter = Read(At(above).Shorter, character);
        }

        count++;
    }

    private ref Node At(int node) => ref pages[node >> PageBits][node & (PageSize - 1)];

    /// <summary>Makes room for so many nodes, and for one more, which tells where those below the last one end.</summary>
    private void Reserve(int nodes)
    {
        while (pages.Count << PageBits <= nodes)
        {
            pages.Add(new Node[PageSize]);
        }
    }

    /// <summary>A node: what has been read, from the end of one or more of the texts.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = sizeof(char))]
    private struct Node
    {
        /// <summary>The character read last.</summary>
        public char Character;

        /// <summary>The first of the nodes below it, which go on to the first of those below the next node.</summary>
        public int Below;

        /// <summary>The node of the longest part of what has been read that leaves out what was read first.</summary>
        public int Shorter;

        /// <summary>The first text in the list that starts here; <see cref="None"/> when none does.</summary>
        public int First;
    }
}
