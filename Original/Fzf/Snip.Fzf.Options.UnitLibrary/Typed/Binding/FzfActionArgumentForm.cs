namespace Snip.Fzf.Options.Typed.Binding;

/// <summary>How a bound action was written with its argument, as fzf 0.76.0's <c>isExecuteAction</c> reads it.</summary>
public enum FzfActionArgumentForm
{
    /// <summary>An action without an argument: <c>down</c>, <c>abort</c>.</summary>
    None,

    /// <summary>An argument after a colon, running to the end of the binding: <c>execute:echo {}</c>.</summary>
    Colon,

    /// <summary>An argument between delimiters, such as <c>()</c>, <c>[]</c>, <c>{}</c>, <c>&lt;&gt;</c> or a repeated <c>~!@#$%^&amp;*;/|</c>: <c>reload(ls)</c>.</summary>
    Delimited,
}
