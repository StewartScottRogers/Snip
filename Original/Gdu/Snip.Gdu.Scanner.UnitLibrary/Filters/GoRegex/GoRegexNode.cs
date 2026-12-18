namespace Snip.Gdu.Scanner.Filters.GoRegex;

/// <summary>One parsed piece of a Go pattern, already written as .NET, keeping the repetitions Go's <c>repeatIsValid</c> walks.</summary>
internal sealed class GoRegexNode
{
    private readonly IReadOnlyList<GoRegexNode> _children;
    private readonly int _countedMaximum;

    private GoRegexNode(string dotNet, IReadOnlyList<GoRegexNode> children, int countedMaximum)
    {
        DotNet = dotNet;
        _children = children;
        _countedMaximum = countedMaximum;
    }

    /// <summary>Gets the .NET pattern.</summary>
    public string DotNet { get; }

    /// <summary>Makes a node with nothing inside it: a class, an anchor or an assertion.</summary>
    /// <param name="dotNet">Its .NET pattern.</param>
    /// <returns>The node.</returns>
    public static GoRegexNode Leaf(string dotNet) => new(dotNet, [], 0);

    /// <summary>Makes a group of alternatives, each a sequence of nodes.</summary>
    /// <param name="alternatives">The alternatives.</param>
    /// <returns>The node, written <c>(?:a|b)</c>.</returns>
    public static GoRegexNode Group(IReadOnlyList<IReadOnlyList<GoRegexNode>> alternatives) =>
        new(
            $"(?:{string.Join('|', alternatives.Select(sequence => string.Concat(sequence.Select(node => node.DotNet))))})",
            [.. alternatives.SelectMany(sequence => sequence)],
            0);

    /// <summary>Makes a repetition of a node.</summary>
    /// <param name="repeated">The node repeated.</param>
    /// <param name="quantifier">The .NET quantifier, lazy or not.</param>
    /// <param name="minimum">For <c>{n,m}</c>, n; ignored otherwise.</param>
    /// <param name="maximum">For <c>{n,m}</c>, m, or -1 for <c>{n,}</c>; ignored otherwise.</param>
    /// <param name="counted">Whether it is a <c>{n,m}</c> count rather than <c>*</c>, <c>+</c> or <c>?</c>.</param>
    /// <returns>The node.</returns>
    public static GoRegexNode Repeat(GoRegexNode repeated, string quantifier, int minimum, int maximum, bool counted)
    {
        string dotNet = $"(?:{repeated.DotNet}){quantifier}";
        if (!counted)
        {
            return new(dotNet, [repeated], 0);
        }

        // Go's repeatIsValid: a {0} repeats nothing, so nothing inside it counts.
        return maximum == 0 ? new(dotNet, [], 0) : new(dotNet, [repeated], maximum < 0 ? minimum : maximum);
    }

    /// <summary>Tells whether the counted repetitions nested here stay within the limit, as Go's <c>repeatIsValid</c> does.</summary>
    /// <param name="limit">The most copies of the innermost piece, 1000 in Go.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    public bool RepeatIsValid(int limit)
    {
        if (_countedMaximum > limit)
        {
            return false;
        }

        int remaining = _countedMaximum > 0 ? limit / _countedMaximum : limit;
        return _children.All(child => child.RepeatIsValid(remaining));
    }
}
