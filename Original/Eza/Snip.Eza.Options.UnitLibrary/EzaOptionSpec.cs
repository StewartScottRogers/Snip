namespace Snip.Eza.Options;

/// <summary>One option eza takes: its names, how it takes a value and which values it accepts.</summary>
/// <param name="Long">The long name without its dashes, such as <c>level</c>.</param>
/// <param name="Short">The short name, or <see langword="null"/> when the option has none.</param>
/// <param name="Kind">How the option takes its value.</param>
/// <param name="Placeholder">The value's name in eza's messages, such as <c>DEPTH</c>; empty for a switch.</param>
/// <param name="Check">How the value is checked.</param>
/// <param name="ShownValues">The values eza's messages list as possible values.</param>
/// <param name="AcceptedValues">Every value accepted: the shown ones and the hidden aliases.</param>
internal sealed record EzaOptionSpec(
    string Long,
    char? Short,
    EzaOptionKind Kind,
    string Placeholder,
    EzaValueCheck Check,
    IReadOnlyList<string> ShownValues,
    IReadOnlyList<string> AcceptedValues)
{
    /// <summary>The option as eza's messages and usage lines show it, such as <c>--level &lt;DEPTH&gt;</c>.</summary>
    public string Display => Kind switch
    {
        EzaOptionKind.Count => $"--{Long}...",
        EzaOptionKind.Value => $"--{Long} <{Placeholder}>",
        EzaOptionKind.OptionalValue => $"--{Long} [<{Placeholder}>]",
        EzaOptionKind.EqualsValue => $"--{Long}[=<{Placeholder}>]",
        EzaOptionKind.MultiValue => $"--{Long} [<{Placeholder}>...]",
        _ => $"--{Long}",
    };

    /// <summary>Whether the option takes a value at all.</summary>
    public bool TakesValue => Kind is EzaOptionKind.Value or EzaOptionKind.OptionalValue or EzaOptionKind.EqualsValue or EzaOptionKind.MultiValue;
}
