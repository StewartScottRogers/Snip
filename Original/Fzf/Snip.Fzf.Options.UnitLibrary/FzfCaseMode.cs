namespace Snip.Fzf.Options;

/// <summary>How fzf compares letter case: <c>--smart-case</c>, <c>-i</c> or <c>+i</c>.</summary>
public enum FzfCaseMode
{
    /// <summary>Case-insensitive unless the query holds an upper-case letter (<c>--smart-case</c>, the default).</summary>
    Smart,

    /// <summary>Case-insensitive (<c>-i</c>, <c>--ignore-case</c>).</summary>
    Ignore,

    /// <summary>Case-sensitive (<c>+i</c>, <c>--no-ignore-case</c>).</summary>
    Respect,
}
