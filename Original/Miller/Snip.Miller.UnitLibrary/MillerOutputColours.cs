using Snip.Miller.Options;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// When and in which colours a command writes names, values and help, as mlr 6.24.0 decides: <c>-C</c> always, <c>-M</c> never, else
/// <c>NO_COLOR</c> or <c>MLR_NO_COLOR</c> never, else <c>MLR_ALWAYS_COLOR</c> always, else only at a terminal. A colour comes from its flag, else its
/// variable, else is mlr's own; a variable that names no colour is ignored.
/// </summary>
internal sealed class MillerOutputColours
{
    private const string DefaultKeyColor = "bold-underline";
    private const string DefaultValueColor = "plain";
    private const string DefaultHelpColor = "bold-red";

    private readonly MillerColorization colorization;
    private readonly string keyStart;
    private readonly string valueStart;
    private readonly string helpStart;

    /// <summary>Initializes a new instance of the <see cref="MillerOutputColours"/> class, reading the variables.</summary>
    /// <param name="readVariable">Reads an environment variable.</param>
    /// <param name="isProcessOutput">
    /// Whether the command writes to the process's own standard output. Elsewhere, as in the .NET API and the MCP server, <c>MLR_ALWAYS_COLOR</c>
    /// is not read: it speaks for the user of a shell, and the caller gets colours only when it asks for them.
    /// </param>
    public MillerOutputColours(Func<string, string?> readVariable, bool isProcessOutput)
    {
        bool IsSet(string name) => !string.IsNullOrEmpty(readVariable(name));
        string Start(string name, string defaultColor) => MillerColorNames.Escapes(readVariable(name) ?? string.Empty) ?? MillerColorNames.Escapes(defaultColor)!;

        this.colorization = IsSet("NO_COLOR") || IsSet("MLR_NO_COLOR") ? MillerColorization.Never
            : isProcessOutput && IsSet("MLR_ALWAYS_COLOR") ? MillerColorization.Always
            : MillerColorization.Default;
        this.keyStart = Start("MLR_KEY_COLOR", DefaultKeyColor);
        this.valueStart = Start("MLR_VALUE_COLOR", DefaultValueColor);
        this.helpStart = Start("MLR_HELP_COLOR", DefaultHelpColor);
    }

    /// <summary>Gives the colours of names and values.</summary>
    /// <param name="options">The options, with the colour flags of the verbs applied.</param>
    /// <param name="isTerminal">Whether they are written at the end of the chain to a terminal.</param>
    /// <returns>The colours, or <see langword="null"/> when they are written without.</returns>
    public MillerTextColours? OfText(MillerOptions options, bool isTerminal) =>
        this.IsColoured(options, isTerminal) ? new(FlagStart(options.KeyColor) ?? this.keyStart, FlagStart(options.ValueColor) ?? this.valueStart) : null;

    /// <summary>Gives what writes the names that head the parts of a help text.</summary>
    /// <param name="options">The options.</param>
    /// <param name="isTerminal">Whether the help is written to a terminal.</param>
    /// <returns>What gives each name with its colour, or as it is.</returns>
    public Func<string, string> OfHelpHeadings(MillerOptions options, bool isTerminal)
    {
        if (!this.IsColoured(options, isTerminal))
        {
            return name => name;
        }

        string start = FlagStart(options.HelpColor) ?? this.helpStart;
        return name => start + name + MillerTextColours.Reset;
    }

    private static string? FlagStart(string? color) => color is null ? null : MillerColorNames.Escapes(color);

    private bool IsColoured(MillerOptions options, bool isTerminal)
    {
        MillerColorization inForce = options.Colorization == MillerColorization.Default ? this.colorization : options.Colorization;
        return inForce == MillerColorization.Always || (inForce == MillerColorization.Default && isTerminal);
    }
}
