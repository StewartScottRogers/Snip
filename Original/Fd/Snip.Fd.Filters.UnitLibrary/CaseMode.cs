namespace Snip.Fd.Filters;

/// <summary>How the pattern compares letter case.</summary>
public enum CaseMode
{
    /// <summary>Case-insensitive unless the pattern holds an uppercase letter (fd's default).</summary>
    Smart,

    /// <summary>Always case-sensitive (fd's <c>-s</c>).</summary>
    Sensitive,

    /// <summary>Always case-insensitive (fd's <c>-i</c>).</summary>
    Insensitive,
}
