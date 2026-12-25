using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Snip.DotNetRegex;

namespace Snip.Ripgrep.Matcher.Simulation;

/// <summary>Reads a .NET expression into its parts.</summary>
internal sealed class SimulatedExpressionReader
{
    private const RegexOptions MatchingOptions = RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Singleline | RegexOptions.CultureInvariant;

    private static readonly HashSet<string> LookArounds = new(StringComparer.Ordinal) { "(?=", "(?!", "(?<=", "(?<!" };

    private readonly List<PatternToken> tokens;
    private readonly Dictionary<string, int> groupNumbers = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Text, RegexOptions Options), CharacterNode> characters = [];
    private readonly Dictionary<(string Text, RegexOptions Options), PositionNode> positions = [];
    private int groups;
    private int index;

    /// <summary>Reads an expression.</summary>
    /// <param name="expression">A valid .NET expression, without backreferences and conditions, whose groups have the numbers in which they open.</param>
    /// <param name="options">Its options.</param>
    public SimulatedExpressionReader(string expression, RegexOptions options)
    {
        tokens = [.. PatternAtomReader.ReadTokens(expression, options)];
        Root = ReadChoice();
    }

    /// <summary>The whole expression.</summary>
    public SimulatedNode Root { get; }

    /// <summary>The numbers of the named groups.</summary>
    public IReadOnlyDictionary<string, int> GroupNumbers => groupNumbers;

    /// <summary>Whether something that can match no text is repeated.</summary>
    public bool RepeatsWhatMayBeEmpty { get; private set; }

    /// <summary>Reads up to the end of the group, or of the expression, and past it.</summary>
    private ChoiceNode ReadChoice()
    {
        List<SimulatedNode> choices = [];
        List<SimulatedNode> row = [];
        while (index < tokens.Count)
        {
            PatternToken token = tokens[index++];
            if (token is { Atom: null, Text: ")" })
            {
                break;
            }

            if (token is { Atom: null, Text: "|" })
            {
                choices.Add(new SequenceNode(row));
                row = [];
                continue;
            }

            ReadPart(token, row);
        }

        choices.Add(new SequenceNode(row));
        return new ChoiceNode(choices);
    }

    private void ReadPart(PatternToken token, List<SimulatedNode> row)
    {
        if (token.Atom is PatternAtom atom)
        {
            row.Add(ReadAtom(atom, token.Options));
        }
        else if ("*+?{".Contains(token.Text[0], StringComparison.Ordinal))
        {
            row[^1] = Repeat(row[^1], token.Text);
        }
        else if (OpensGroup(token.Text))
        {
            row.Add(ReadGroup(token));
        }

        // What is left are flags such as (?i), which the options of the tokens after them show, and white space and comments under (?x).
    }

    private SimulatedNode ReadAtom(PatternAtom atom, RegexOptions options) =>
        atom.IsAnchor || atom.Text is "\\b" or "\\B" ? PositionOf(atom.Text, options) : CharacterOf(atom.Text, options);

    private SimulatedNode ReadGroup(PatternToken opening)
    {
        if (LookArounds.Contains(opening.Text))
        {
            return ReadLookAround(opening);
        }

        if (opening.Text[^1] == ':')
        {
            return ReadChoice();
        }

        int number = ++groups;
        if (opening.Text.Length > 1)
        {
            groupNumbers[opening.Text["(?<".Length..^1]] = number;
        }

        return new CaptureNode(number, ReadChoice());
    }

    /// <summary>A look-around, which .NET matches as a whole.</summary>
    private PositionNode ReadLookAround(PatternToken opening)
    {
        StringBuilder written = new(opening.Text);
        for (int open = 1; open > 0; index++)
        {
            PatternToken token = tokens[index];
            written.Append(token.Text);
            open += token.Atom is null ? ChangeOfDepth(token.Text) : 0;
        }

        return PositionOf(written.ToString(), opening.Options);
    }

    private static int ChangeOfDepth(string text) => text == ")" ? -1 : OpensGroup(text) ? 1 : 0;

    /// <summary>Whether a piece opens a group, which flags such as <c>(?i)</c> do not.</summary>
    private static bool OpensGroup(string text) => text[0] == '(' && text[^1] != ')';

    private RepetitionNode Repeat(SimulatedNode repeated, string quantifier)
    {
        bool isLazy = index < tokens.Count && tokens[index] is { Atom: null, Text: "?" };
        index += isLazy ? 1 : 0;
        RepeatsWhatMayBeEmpty |= repeated.MayBeEmpty;
        (int least, int? most) = ReadCount(quantifier);

        // What matches no text matches no more when it is repeated.
        return repeated.IsZeroWidth
            ? new RepetitionNode(repeated, Math.Min(least, 1), Math.Min(most ?? 1, 1), isLazy)
            : new RepetitionNode(repeated, least, most, isLazy);
    }

    private static (int Least, int? Most) ReadCount(string quantifier) => quantifier switch
    {
        "*" => (0, null),
        "+" => (1, null),
        "?" => (0, 1),
        _ => ReadBraces(quantifier),
    };

    /// <summary>Reads <c>{2}</c>, <c>{2,}</c> or <c>{2,3}</c>.</summary>
    private static (int Least, int? Most) ReadBraces(string quantifier)
    {
        string[] counts = quantifier[1..^1].Split(',');
        int least = int.Parse(counts[0], CultureInfo.InvariantCulture);
        return (least, counts[^1].Length == 0 ? null : int.Parse(counts[^1], CultureInfo.InvariantCulture));
    }

    private CharacterNode CharacterOf(string text, RegexOptions options)
    {
        (string, RegexOptions) key = (text, options & MatchingOptions);
        return characters.TryGetValue(key, out CharacterNode? known) ? known : characters[key] = new CharacterNode(new CharacterTest(text, options & MatchingOptions));
    }

    private PositionNode PositionOf(string text, RegexOptions options)
    {
        (string, RegexOptions) key = (text, options & MatchingOptions);
        return positions.TryGetValue(key, out PositionNode? known) ? known : positions[key] = new PositionNode(new PositionTest(text, options & MatchingOptions));
    }
}
