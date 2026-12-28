namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>A part of a pattern in PCRE2's syntax. Two parts are equal only when they are the same one.</summary>
internal abstract class Pcre2Node;

/// <summary>A part matched in one step, whose length PCRE2 knows without looking further into the pattern.</summary>
internal abstract class Pcre2Single : Pcre2Node
{
    /// <summary>Whether PCRE2 takes it to have no greatest length, as <c>\X</c> and some extended classes.</summary>
    public bool HasNoLength { get; init; }

    /// <summary>The least and the greatest length PCRE2 takes it to have.</summary>
    public (long Least, long? Most) Length => (1, HasNoLength ? null : 1);
}

/// <summary>One character out of a class.</summary>
/// <param name="characters">The class.</param>
internal sealed class Pcre2Character(CharacterClass characters) : Pcre2Single
{
    /// <summary>The class.</summary>
    public CharacterClass Characters { get; } = characters;
}

/// <summary>What <c>\R</c> matches: the end of a line in any of its spellings.</summary>
/// <param name="isUnicode">Whether those outside ASCII count.</param>
internal sealed class Pcre2LineBreak(bool isUnicode) : Pcre2Node
{
    /// <summary>Whether those outside ASCII count.</summary>
    public bool IsUnicode { get; } = isUnicode;
}

/// <summary>What <c>\X</c> matches: one grapheme cluster.</summary>
/// <param name="isUnicode">Whether the pattern matches characters; else only a carriage return and line feed are a cluster of two.</param>
internal sealed class Pcre2GraphemeCluster(bool isUnicode) : Pcre2Single
{
    /// <summary>Whether the pattern matches characters.</summary>
    public bool IsUnicode { get; } = isUnicode;
}

/// <summary>A place in the text, such as the start of a line.</summary>
/// <param name="kind">Which.</param>
/// <param name="flags">The settings where it stands.</param>
internal sealed class Pcre2Position(Pcre2PositionKind kind, Pcre2Flags flags) : Pcre2Node
{
    /// <summary>Which.</summary>
    public Pcre2PositionKind Kind { get; } = kind;

    /// <summary>The settings where it stands.</summary>
    public Pcre2Flags Flags { get; } = flags;
}

/// <summary>Parts one after the other. No parts match an empty text.</summary>
/// <param name="parts">The parts.</param>
internal sealed class Pcre2Sequence(IReadOnlyList<Pcre2Node> parts) : Pcre2Node
{
    /// <summary>The parts.</summary>
    public IReadOnlyList<Pcre2Node> Parts { get; } = parts;
}

/// <summary>A group: one alternative or more in parentheses.</summary>
/// <param name="kind">What kind of parentheses.</param>
/// <param name="number">The number of a group that captures; else 0.</param>
/// <param name="branches">The alternatives.</param>
internal sealed class Pcre2Group(Pcre2GroupKind kind, int number, IReadOnlyList<Pcre2Node> branches) : Pcre2Node
{
    /// <summary>Whether it is a look-around that can be gone back into, as <c>(?*...)</c> is.</summary>
    public bool IsNonAtomic { get; init; }

    /// <summary>Whether what it matches has to be a script run, as in <c>(*script_run:...)</c>.</summary>
    public bool IsScriptRun { get; init; }

    /// <summary>What kind of parentheses.</summary>
    public Pcre2GroupKind Kind { get; } = kind;

    /// <summary>The number of a group that captures; else 0.</summary>
    public int Number { get; } = number;

    /// <summary>The alternatives.</summary>
    public IReadOnlyList<Pcre2Node> Branches { get; } = branches;

    /// <summary>Whether it only looks at the text around it.</summary>
    public bool IsLookAround => IsLookAhead || IsLookBehind;

    /// <summary>Whether it looks at the text after it.</summary>
    public bool IsLookAhead => Kind is Pcre2GroupKind.LookAhead or Pcre2GroupKind.NegativeLookAhead;

    /// <summary>Whether it looks at the text before it.</summary>
    public bool IsLookBehind => Kind is Pcre2GroupKind.LookBehind or Pcre2GroupKind.NegativeLookBehind;
}

/// <summary>A part that is repeated.</summary>
/// <param name="part">The part.</param>
/// <param name="least">The least number of times.</param>
/// <param name="most">The greatest number of times; null when there is none.</param>
/// <param name="kind">How many times are tried first.</param>
internal sealed class Pcre2Repetition(Pcre2Node part, int least, int? most, Pcre2RepetitionKind kind) : Pcre2Node
{
    /// <summary>The part.</summary>
    public Pcre2Node Part { get; } = part;

    /// <summary>The least number of times.</summary>
    public int Least { get; } = least;

    /// <summary>The greatest number of times; null when there is none.</summary>
    public int? Most { get; } = most;

    /// <summary>How many times are tried first.</summary>
    public Pcre2RepetitionKind Kind { get; } = kind;
}

/// <summary>What a group captured, once more.</summary>
/// <param name="group">The group.</param>
/// <param name="ignoresCase">Whether case is ignored.</param>
internal sealed class Pcre2BackReference(Pcre2GroupReference group, bool ignoresCase) : Pcre2Node
{
    /// <summary>The group.</summary>
    public Pcre2GroupReference Group { get; } = group;

    /// <summary>Whether case is ignored.</summary>
    public bool IgnoresCase { get; } = ignoresCase;

    /// <summary>Whether a letter of ASCII and one outside it are then never the same, as after <c>(?r)</c>.</summary>
    public bool IsCaselessRestricted { get; init; }
}

/// <summary>A call of a group's pattern, or of the whole pattern, as in <c>(?1)</c> or <c>(?R)</c>.</summary>
/// <param name="group">The group; its number is 0 for the whole pattern.</param>
internal sealed class Pcre2Call(Pcre2GroupReference group) : Pcre2Node
{
    /// <summary>The group.</summary>
    public Pcre2GroupReference Group { get; } = group;
}

/// <summary>A verb such as <c>(*SKIP)</c> that says how to go on, or a mark it can name.</summary>
/// <param name="kind">Which.</param>
/// <param name="name">What follows its colon; empty when nothing does.</param>
internal sealed class Pcre2Verb(Pcre2VerbKind kind, string name) : Pcre2Node
{
    /// <summary>Which.</summary>
    public Pcre2VerbKind Kind { get; } = kind;

    /// <summary>What follows its colon; empty when nothing does.</summary>
    public string Name { get; } = name;
}

/// <summary>A choice between two parts by a condition.</summary>
/// <param name="group">The group that must have captured something; null when the condition is another.</param>
/// <param name="lookAround">The condition as a look-around; null when it is another. With neither, the condition is never true.</param>
/// <param name="branches">What is matched when the condition is true, and what when it is not, if there is such a part.</param>
internal sealed class Pcre2Conditional(Pcre2GroupReference? group, Pcre2Node? lookAround, IReadOnlyList<Pcre2Node> branches) : Pcre2Node
{
    /// <summary>The group that must have captured something; null when the condition is another.</summary>
    public Pcre2GroupReference? Group { get; } = group;

    /// <summary>Whether it only defines groups to be called, and never matches anything.</summary>
    public bool IsDefinition => Group is null && LookAround is null;

    /// <summary>The condition as a look-around; null when it is another.</summary>
    public Pcre2Node? LookAround { get; } = lookAround;

    /// <summary>What is matched when the condition is true, and what when it is not, if there is such a part.</summary>
    public IReadOnlyList<Pcre2Node> Branches { get; } = branches;
}
