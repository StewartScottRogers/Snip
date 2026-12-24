namespace Snip.Fd.Help;

/// <summary>One argument as fd's help describes it.</summary>
/// <param name="Short">The short name with its dash, or an empty string.</param>
/// <param name="Long">The long name with its dashes, or an empty string.</param>
/// <param name="Value">What follows the names: the value's notation, such as <c> &lt;depth&gt;</c>, or an empty string. The whole label of a positional argument.</param>
/// <param name="Summary">What <c>-h</c> says, or <see langword="null"/> when <c>-h</c> leaves the argument out.</param>
/// <param name="Description">What <c>--help</c> says.</param>
internal sealed record FdHelpArgument(string Short, string Long, string Value, string? Summary, string Description)
{
    /// <summary>The values <c>--help</c> lists with what each does.</summary>
    public IReadOnlyList<(string Name, string Meaning)> PossibleValues { get; init; } = [];

    /// <summary>The default value both help texts name, or <see langword="null"/>.</summary>
    public string? Default { get; init; }

    /// <summary>Whether only fd built for Linux or macOS has the argument.</summary>
    public bool IsUnixOnly { get; init; }
}
