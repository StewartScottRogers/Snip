namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// Translates the groups of an Oniguruma pattern: capturing groups (numbered from the left, named or not), named
/// groups <c>(?&lt;name&gt;…)</c> and <c>(?'name'…)</c>, conditionals <c>(?(1)…)</c> and <c>(?(&lt;name&gt;)…)</c>,
/// look-arounds, atomic groups, comments and inline options (<c>i</c>, <c>m</c>, <c>s</c> passed to .NET, whose
/// Perl-style meanings match; <c>x</c> kept by the translation).
/// </summary>
internal sealed class JqPatternGroups
{
    private const string OptionLetters = "imsx-";
    private readonly JqPatternReader reader;
    private readonly JqPatternWriter writer;
    private readonly Dictionary<char, Action> openers;

    /// <summary>Initializes a new instance of the <see cref="JqPatternGroups"/> class.</summary>
    /// <param name="reader">The pattern being read.</param>
    /// <param name="writer">The .NET pattern being written.</param>
    public JqPatternGroups(JqPatternReader reader, JqPatternWriter writer)
    {
        this.reader = reader;
        this.writer = writer;
        openers = new()
        {
            [':'] = () => writer.OpenGroup("(?:", true),
            ['>'] = () => writer.OpenGroup("(?>", true),
            ['='] = () => writer.OpenGroup("(?=", false),
            ['!'] = () => writer.OpenGroup("(?!", false),
            ['#'] = Comment,
            ['<'] = AngleGroup,
            ['\''] = () => NamedGroup('\''),
            ['('] = Conditional,
        };
    }

    /// <summary>Gets whether a group name is one Oniguruma accepts: word characters, the first not a digit.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Whether it is valid.</returns>
    public static bool IsValidName(string name)
    {
        return name.Length > 0 && !char.IsAsciiDigit(name[0]) && name.All(character => char.IsLetterOrDigit(character) || character == '_');
    }

    /// <summary>Translates a group's opening, the <c>(</c> already read.</summary>
    public void Open()
    {
        if (!reader.TryTake('?'))
        {
            writer.OpenCapturingGroup(null);
            return;
        }

        char kind = reader.AtEnd ? throw EndInGroup() : reader.Next();
        if (openers.TryGetValue(kind, out Action? open))
        {
            open();
        }
        else
        {
            Options(kind);
        }
    }

    private static Evaluator.Engine.JqError EndInGroup() => JqRegexFailure.Of("end pattern in group");

    private static Evaluator.Engine.JqError UndefinedOption() => JqRegexFailure.Of("undefined group option");

    private static string WithoutExtended(string letters) => letters.Replace("x", string.Empty, StringComparison.Ordinal);

    private void Comment()
    {
        _ = reader.TryTakeUntil(')', out _) ? 0 : throw EndInGroup();
    }

    private void AngleGroup()
    {
        if (reader.TryTake('='))
        {
            writer.OpenGroup("(?<=", false);
        }
        else if (reader.TryTake('!'))
        {
            writer.OpenGroup("(?<!", false);
        }
        else
        {
            NamedGroup('>');
        }
    }

    private void NamedGroup(char closer)
    {
        if (!reader.TryTakeUntil(closer, out string name))
        {
            throw JqRegexFailure.Of(name.Length == 0 ? "end pattern with unmatched parenthesis" : $"invalid group name <{name}>");
        }

        string valid = name.Length == 0 ? throw JqRegexFailure.Of("group name is empty") : name;
        writer.OpenCapturingGroup(IsValidName(valid) ? valid : throw JqRegexFailure.Of($"invalid group name <{name}>"));
    }

    private void Conditional()
    {
        string condition = reader.TryTakeUntil(')', out string text) ? text : throw EndInGroup();
        if (IsNumber(condition))
        {
            writer.OpenGroup($"(?({condition})", true, mayBeEmpty: true);
            return;
        }

        writer.OpenNamedConditional(ConditionName(condition));
    }

    private static bool IsNumber(string text) => text.Length > 0 && text.All(JqCharacterTests.Digit);

    private static string ConditionName(string condition)
    {
        string name = condition.Length > 2 && "<'".Contains(condition[0], StringComparison.Ordinal) ? condition[1..^1] : string.Empty;
        return IsValidName(name) ? name : throw JqRegexFailure.Of($"invalid group name <{condition}>");
    }

    private void Options(char first)
    {
        string letters = OptionLetters.Contains(first, StringComparison.Ordinal)
            ? first + reader.TakeWhile(letter => OptionLetters.Contains(letter, StringComparison.Ordinal))
            : throw UndefinedOption();
        char end = reader.AtEnd ? throw EndInGroup() : reader.Next();
        string[] parts = (letters + "-").Split('-', 3);
        OpenOptions(end, WithoutExtended(parts[0]), WithoutExtended(parts[1]));
        writer.Extended = Extended(parts[0], parts[1]);
    }

    private bool Extended(string on, string off)
    {
        return on.Contains('x', StringComparison.Ordinal) || (writer.Extended && !off.Contains('x', StringComparison.Ordinal));
    }

    private void OpenOptions(char end, string on, string off)
    {
        string options = on + (off.Length > 0 ? "-" + off : string.Empty);
        if (end == ':')
        {
            writer.OpenGroup($"(?{options}:", true);
            return;
        }

        string inline = end == ')' ? $"(?{options})" : throw UndefinedOption();
        writer.Separator(options.Length > 0 ? inline : string.Empty);
    }
}
