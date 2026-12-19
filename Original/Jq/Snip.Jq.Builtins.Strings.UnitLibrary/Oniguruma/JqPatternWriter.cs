using System.Text;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// Builds the .NET pattern a translated Oniguruma pattern becomes: it numbers every capturing group from the left as
/// Oniguruma does (named ones too, under ONIG_OPTION_CAPTURE_GROUP), remembers the last thing a quantifier can follow,
/// and rewrites what .NET lacks around it (possessive quantifiers, a quantifier on a quantifier).
/// </summary>
internal sealed class JqPatternWriter
{
    private const char NameMark = '\uE000';
    private readonly StringBuilder output = new();
    private readonly Stack<(int Start, bool Quantifiable, bool Extended)> openGroups = [];
    private readonly List<string?> groupNames = [];
    private readonly List<string> referencedNames = [];
    private int atomStart;
    private JqAtomKind atomKind = JqAtomKind.None;

    /// <summary>Gets or sets whether white space and <c>#</c> comments are ignored where the writer now is.</summary>
    public bool Extended { get; set; }

    /// <summary>Gets each capturing group's name, or null for an unnamed group, group 1 first.</summary>
    public IReadOnlyList<string?> GroupNames => groupNames;

    /// <summary>Appends something a quantifier may follow: a character, a class, an escape.</summary>
    /// <param name="text">The .NET text.</param>
    public void Atom(string text) => Append(text, JqAtomKind.Quantifiable);

    /// <summary>Appends something Oniguruma will not let a quantifier follow: an anchor.</summary>
    /// <param name="text">The .NET text.</param>
    public void Anchor(string text) => Append(text, JqAtomKind.Unquantifiable);

    /// <summary>Appends something that leaves nothing to quantify: an alternation bar, an inline option.</summary>
    /// <param name="text">The .NET text.</param>
    public void Separator(string text) => Append(text, JqAtomKind.None);

    /// <summary>Opens a group.</summary>
    /// <param name="text">The .NET opening, as <c>(?:</c>.</param>
    /// <param name="quantifiable">Whether a quantifier may follow the group once closed (not a look-around).</param>
    public void OpenGroup(string text, bool quantifiable)
    {
        openGroups.Push((output.Length, quantifiable, Extended));
        Separator(text);
    }

    /// <summary>Opens a capturing group, numbered after every group opened before it.</summary>
    /// <param name="name">The group's name, or null.</param>
    public void OpenCapturingGroup(string? name)
    {
        groupNames.Add(name);
        OpenGroup($"(?<{groupNames.Count}>", true);
    }

    /// <summary>Closes the innermost open group, or writes a stray <c>)</c> for .NET to refuse.</summary>
    public void CloseGroup()
    {
        if (!openGroups.TryPop(out (int Start, bool Quantifiable, bool Extended) group))
        {
            Separator(")");
            return;
        }

        output.Append(')');
        atomStart = group.Start;
        atomKind = group.Quantifiable ? JqAtomKind.Quantifiable : JqAtomKind.Unquantifiable;
        Extended = group.Extended;
    }

    /// <summary>Applies a quantifier to the last atom.</summary>
    /// <param name="quantifier">The .NET quantifier, with <c>?</c> when lazy.</param>
    /// <param name="possessive">Whether it is possessive (a trailing <c>+</c>).</param>
    public void Quantify(string quantifier, bool possessive)
    {
        if (atomKind == JqAtomKind.Unquantifiable)
        {
            throw JqRegexFailure.Of("target of repeat operator is invalid");
        }

        if (atomKind == JqAtomKind.Quantified)
        {
            Wrap("(?:");
        }

        output.Append(quantifier);
        if (possessive)
        {
            Wrap("(?>");
        }

        atomKind = atomKind == JqAtomKind.None ? JqAtomKind.None : JqAtomKind.Quantified;
    }

    /// <summary>Appends a back-reference to the group with a name, resolved once every group is known.</summary>
    /// <param name="name">The name.</param>
    public void NameReference(string name)
    {
        referencedNames.Add(name);
        Atom($"(?:\\k<{NameMark}{referencedNames.Count - 1}{NameMark}>)");
    }

    /// <summary>Opens a conditional group testing whether the group with a name took part, resolved once every group is known.</summary>
    /// <param name="name">The name.</param>
    public void OpenNamedConditional(string name)
    {
        referencedNames.Add(name);
        OpenGroup($"(?({NameMark}{referencedNames.Count - 1}{NameMark})", true);
    }

    /// <summary>Gets the finished .NET pattern.</summary>
    /// <returns>The pattern.</returns>
    public string Finish()
    {
        string pattern = output.ToString();
        for (int index = 0; index < referencedNames.Count; index++)
        {
            int group = groupNames.LastIndexOf(referencedNames[index]) + 1;
            pattern = group > 0
                ? pattern.Replace($"{NameMark}{index}{NameMark}", group.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
                : throw JqRegexFailure.Of($"undefined name <{referencedNames[index]}> reference");
        }

        return pattern;
    }

    private void Append(string text, JqAtomKind kind)
    {
        atomStart = output.Length;
        output.Append(text);
        atomKind = kind;
    }

    private void Wrap(string opening)
    {
        output.Insert(atomStart, opening).Append(')');
    }
}
