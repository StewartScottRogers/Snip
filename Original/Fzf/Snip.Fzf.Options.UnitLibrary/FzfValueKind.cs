namespace Snip.Fzf.Options;

/// <summary>How an fzf option takes its value.</summary>
internal enum FzfValueKind
{
    /// <summary>No value; <c>--name=VALUE</c> is an error.</summary>
    Flag,

    /// <summary>A value, attached with <c>=</c> or the next argument whatever it starts with.</summary>
    Required,

    /// <summary>An optional value: attached with <c>=</c>, or the next argument unless it starts with <c>-</c> or <c>+</c>.</summary>
    OptionalString,

    /// <summary>An optional integer: attached with <c>=</c>, or the next argument when it is an integer.</summary>
    OptionalInteger,

    /// <summary>One or more values: the next arguments up to one that starts with <c>-</c>.</summary>
    ValueList,
}
