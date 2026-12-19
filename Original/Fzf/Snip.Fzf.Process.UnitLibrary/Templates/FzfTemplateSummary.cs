namespace Snip.Fzf.Process.Templates;

/// <summary>
/// What the placeholders of a command template ask for, translated from <c>hasPreviewFlags</c> in fzf
/// 0.76.0's <c>src/terminal.go</c> (MIT). Escaped placeholders count for nothing.
/// </summary>
/// <param name="HasPlaceholder">Whether the template has any placeholder.</param>
/// <param name="Plus">Whether any placeholder has the <c>+</c> flag.</param>
/// <param name="Asterisk">Whether any placeholder has the <c>*</c> flag.</param>
/// <param name="ForceUpdate">Whether any placeholder reads the query or a <c>{fzf:...}</c> value.</param>
public sealed record FzfTemplateSummary(bool HasPlaceholder, bool Plus, bool Asterisk, bool ForceUpdate)
{
    /// <summary>Summarises the placeholders of <paramref name="template"/>.</summary>
    /// <param name="template">The command template.</param>
    /// <returns>The summary.</returns>
    public static FzfTemplateSummary Of(string template)
    {
        ArgumentNullException.ThrowIfNull(template);
        FzfPlaceholderFlags all = FzfPlaceholderFlags.None;
        bool hasPlaceholder = false;
        foreach (FzfPlaceholder placeholder in FzfPlaceholder.Pattern.Matches(template).Select(match => FzfPlaceholder.Parse(match.Value)).Where(placeholder => !placeholder.Escaped))
        {
            hasPlaceholder = true;
            all |= placeholder.Flags;
        }

        return new FzfTemplateSummary(
            hasPlaceholder,
            all.HasFlag(FzfPlaceholderFlags.Plus),
            all.HasFlag(FzfPlaceholderFlags.Asterisk),
            all.HasFlag(FzfPlaceholderFlags.ForceUpdate));
    }
}
