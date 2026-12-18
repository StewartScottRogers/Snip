namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>
/// One <c>add_argument</c> call: an option when <see cref="OptionStrings"/> is not empty, a
/// positional argument named by <see cref="Dest"/> when it is.
/// </summary>
public sealed class Argument
{
    /// <summary>The option strings, such as <c>-c</c> and <c>--columns</c>; empty for a positional argument.</summary>
    public IReadOnlyList<string> OptionStrings { get; init; } = [];

    /// <summary>
    /// The <c>dest=</c>; required for a positional argument. For an option, <see langword="null"/>
    /// takes argparse's: the first long option string (else the first) without its dashes, <c>-</c> as <c>_</c>.
    /// </summary>
    public string? Dest { get; init; }

    /// <summary>The <c>action=</c>; <see cref="ArgumentAction.Store"/> by default.</summary>
    public ArgumentAction Action { get; init; } = ArgumentAction.Store;

    /// <summary>The <c>nargs=</c> of a <see cref="ArgumentAction.Store"/> or <see cref="ArgumentAction.Append"/>; the other actions take no strings.</summary>
    public ArgumentNargs Nargs { get; init; } = ArgumentNargs.Single;

    /// <summary>The <c>default=</c>; <see langword="null"/> takes the action's own (<see langword="false"/> for store_true, <see langword="true"/> for store_false).</summary>
    public object? Default { get; init; }

    /// <summary>The <c>const=</c>: the value of an option with <c>nargs='?'</c> given without one.</summary>
    public object? Const { get; init; }

    /// <summary>The <c>type=</c>; <see langword="null"/> keeps the string.</summary>
    public ArgumentType? Type { get; init; }

    /// <summary>The <c>choices=</c>, as values of the argument's type; <see langword="null"/> allows any.</summary>
    public IReadOnlyList<object>? Choices { get; init; }

    /// <summary>The <c>help=</c>, with argparse's <c>%(name)s</c> and <c>%%</c> expansion.</summary>
    public string? Help { get; init; }

    /// <summary>The <c>metavar=</c>.</summary>
    public string? Metavar { get; init; }

    /// <summary>The <c>version=</c> text of a <see cref="ArgumentAction.Version"/>; <c>%(prog)s</c> is the program name.</summary>
    public string? Version { get; init; }
}
