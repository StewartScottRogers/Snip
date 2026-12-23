using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>Finds the capture groups that may give a scope: those outside every lookahead and lookbehind. syntect drops
/// the <c>captures</c> of the others when it loads a pattern (<c>get_consuming_capture_indexes</c> in
/// src/parsing/yaml_load.rs), and does not count a named group.</summary>
internal static class ConsumingCaptureGroups
{
    private static readonly Regex GroupOpening = new(@"\G\((?:(?<look>\?<?[=!])|(?<other>\?))?", RegexOptions.CultureInvariant);

    /// <summary>Returns the entries of <paramref name="captures"/> whose group is outside every lookaround of the pattern.</summary>
    /// <param name="captures">The scopes by group number.</param>
    /// <param name="pattern">The Oniguruma pattern, variables substituted.</param>
    /// <returns>The entries kept, in their order.</returns>
    public static IReadOnlyDictionary<int, IReadOnlyList<string>> Keep(IReadOnlyDictionary<int, IReadOnlyList<string>> captures, string pattern)
    {
        if (captures.Count == 0)
        {
            return captures;
        }

        HashSet<int> consuming = Find(pattern);
        return captures.Where(capture => consuming.Contains(capture.Key)).ToDictionary(capture => capture.Key, capture => capture.Value);
    }

    private static HashSet<int> Find(string pattern)
    {
        HashSet<int> consuming = [0];
        Stack<bool> enclosing = new();
        bool inLookaround = false;
        int groups = 0;
        int position = 0;
        while (position < pattern.Length)
        {
            if (pattern[position] == '(')
            {
                Match opening = GroupOpening.Match(pattern, position);
                enclosing.Push(inLookaround);
                inLookaround |= opening.Groups["look"].Success;
                if (opening.Length == 1)
                {
                    groups++;
                    AddUnless(inLookaround, groups, consuming);
                }
            }
            else if (pattern[position] == ')')
            {
                inLookaround = enclosing.TryPop(out bool outer) && outer;
            }

            position = Next(pattern, position);
        }

        return consuming;
    }

    private static void AddUnless(bool inLookaround, int group, HashSet<int> consuming)
    {
        if (!inLookaround)
        {
            consuming.Add(group);
        }
    }

    private static int Next(string pattern, int position) => pattern[position] switch
    {
        '\\' => position + 2,
        '[' => OnigurumaClassSkipper.EndOf(pattern, position),
        _ => position + 1,
    };
}
