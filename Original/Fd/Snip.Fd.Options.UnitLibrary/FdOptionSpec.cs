using Snip.Fd.Filters;

namespace Snip.Fd.Options;

/// <summary>One option of the ported slice: its names, how it takes values and what it sets.</summary>
/// <param name="Long">The long name without <c>--</c>.</param>
/// <param name="Short">The short name, or <c>\0</c> for an option with none.</param>
/// <param name="Kind">How it takes values.</param>
/// <param name="UsageToken">How clap names it in usage lines and errors, e.g. <c>--type &lt;filetype&gt;</c>.</param>
/// <param name="Apply">Sets the option's values on the options; the account lookup resolves an <c>--owner</c> name.</param>
internal sealed record FdOptionSpec(
    string Long,
    char Short,
    FdOptionKind Kind,
    string UsageToken,
    Func<FdOptions, IReadOnlyList<string>, IAccountLookup, FdOptions> Apply)
{
    /// <summary>
    /// The usage token of the option this one undoes, or <see langword="null"/>. fd hides an option that undoes
    /// another, so clap's usage line lists neither.
    /// </summary>
    public string? Undoes { get; init; }

    /// <summary>
    /// The usage token of an option that this one and that one undo in each other, or <see langword="null"/>: the last one given wins, and
    /// clap's usage line lists it alone.
    /// </summary>
    public string? Replaces { get; init; }

    /// <summary>Whether clap's usage line leaves the option out though it undoes nothing: fd hides it from its help too.</summary>
    public bool LeftOutOfUsage { get; init; }

    /// <summary>Whether the next argument is the value even when it starts with a dash, as <c>-1k</c> does, or <c>--</c>.</summary>
    public bool TakesValueStartingWithDash { get; init; }

    /// <summary>Whether a repeat moves the option to the end of the used options, as clap's overriding actions do.</summary>
    public bool MovesOnRepeat => Kind is FdOptionKind.Flag or FdOptionKind.SingleValue or FdOptionKind.OptionalAttachedValue;
}
