namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>An <see cref="Argument"/> with argparse's defaults filled in: argparse's <c>Action</c> object.</summary>
internal sealed class ParserAction
{
    internal ParserAction(Argument argument)
    {
        OptionStrings = argument.OptionStrings;
        Kind = argument.Action;
        Dest = DestinationOf(argument);
        Nargs = NargsOf(argument);
        Default = DefaultOf(argument);
        Const = argument.Const;
        Type = argument.Type;
        Choices = argument.Choices;
        Help = HelpOf(argument);
        Metavar = argument.Metavar;
        Version = argument.Version ?? string.Empty;
        Required = IsRequired(IsPositional, Nargs);
    }

    private static readonly Dictionary<ArgumentAction, object> ActionDefaults = new()
    {
        [ArgumentAction.StoreTrue] = false,
        [ArgumentAction.StoreFalse] = true,
    };

    internal IReadOnlyList<string> OptionStrings { get; }

    internal bool IsPositional => OptionStrings.Count == 0;

    internal ArgumentAction Kind { get; }

    /// <summary>The destination, or <see langword="null"/> for argparse's <c>SUPPRESS</c> (help and version).</summary>
    internal string? Dest { get; }

    internal ArgumentNargs Nargs { get; }

    internal bool TakesNoStrings => Nargs == ArgumentNargs.Exactly(0);

    internal object? Default { get; }

    internal object? Const { get; }

    internal ArgumentType? Type { get; }

    internal IReadOnlyList<object>? Choices { get; }

    internal string? Help { get; }

    internal string? Metavar { get; }

    internal string Version { get; }

    internal bool Required { get; }

    /// <summary>argparse's <c>_get_action_name</c>: how an error names the argument.</summary>
    internal string Name => IsPositional ? Metavar ?? Dest! : string.Join('/', OptionStrings);

    private static string? HelpOf(Argument argument) =>
        argument.Action == ArgumentAction.Version ? argument.Help ?? "show program's version number and exit" : argument.Help;

    private static ArgumentNargs NargsOf(Argument argument) =>
        argument.Action is ArgumentAction.Store or ArgumentAction.Append ? argument.Nargs : ArgumentNargs.Exactly(0);

    private static object? DefaultOf(Argument argument) => argument.Default ?? ActionDefaults.GetValueOrDefault(argument.Action);

    // _get_positional_kwargs: a positional is required unless it may take no strings.
    private static bool IsRequired(bool isPositional, ArgumentNargs nargs) =>
        isPositional && nargs.Kind is not (ArgumentNargsKind.Optional or ArgumentNargsKind.ZeroOrMore);

    private static string? DestinationOf(Argument argument) => argument.Action is ArgumentAction.Help or ArgumentAction.Version
        ? null
        : argument.Dest ?? InferredDestinationOf(argument);

    private static string InferredDestinationOf(Argument argument)
    {
        if (argument.OptionStrings.Count == 0)
        {
            throw new ArgumentException("A positional argument needs a Dest.", nameof(argument));
        }

        string first = argument.OptionStrings.FirstOrDefault(option => option.StartsWith("--", StringComparison.Ordinal))
            ?? argument.OptionStrings[0];
        return first.TrimStart('-').Replace('-', '_');
    }
}
