namespace Snip.Eza.Options;

/// <summary>How an eza option takes its value, as eza's argument parser (clap) reads it.</summary>
internal enum EzaOptionKind
{
    /// <summary>A switch with no value, such as <c>--long</c>.</summary>
    Flag,

    /// <summary>A switch that counts how often it is given (<c>-a</c>, shown as <c>--all...</c>).</summary>
    Count,

    /// <summary>An option that needs a value, from <c>=</c>, the rest of a short bundle or the next argument.</summary>
    Value,

    /// <summary>An option whose value is optional and, when not given with <c>=</c>, is the next argument unless that looks like an option.</summary>
    OptionalValue,

    /// <summary>An option whose value is optional and only given with <c>=</c> (<c>--code[=MODE]</c>).</summary>
    EqualsValue,

    /// <summary>An option that takes every following argument that does not look like an option, each split at commas.</summary>
    MultiValue,

    /// <summary><c>-?</c>/<c>--help</c>: stops parsing and asks for the help text.</summary>
    Help,

    /// <summary><c>-v</c>/<c>--version</c>: stops parsing and asks for the version text.</summary>
    Version,
}
