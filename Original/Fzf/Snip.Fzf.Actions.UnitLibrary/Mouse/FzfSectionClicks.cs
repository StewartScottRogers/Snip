namespace Snip.Fzf.Actions.Mouse;

/// <summary>
/// Where the header and footer were last clicked, for <c>FZF_CLICK_HEADER_LINE</c>, <c>FZF_CLICK_HEADER_COLUMN</c>,
/// <c>FZF_CLICK_FOOTER_LINE</c> and <c>FZF_CLICK_FOOTER_COLUMN</c>: counted from 1, and 0 before any click.
/// <see cref="FzfClickedWords"/> finds the word there.
/// </summary>
public sealed class FzfSectionClicks
{
    /// <summary>Gets the header line, counted from the top over <c>--header</c> and <c>--header-lines</c> together.</summary>
    public int HeaderLine { get; private set; }

    /// <summary>Gets the header column.</summary>
    public int HeaderColumn { get; private set; }

    /// <summary>Gets the footer line.</summary>
    public int FooterLine { get; private set; }

    /// <summary>Gets the footer column.</summary>
    public int FooterColumn { get; private set; }

    /// <summary>Notes a click on the header.</summary>
    /// <param name="line">The line, from 1.</param>
    /// <param name="column">The column, from 1.</param>
    public void ClickHeader(int line, int column) => (HeaderLine, HeaderColumn) = (line, column);

    /// <summary>Notes a click on the footer.</summary>
    /// <param name="line">The line, from 1.</param>
    /// <param name="column">The column, from 1.</param>
    public void ClickFooter(int line, int column) => (FooterLine, FooterColumn) = (line, column);

    /// <summary>Forgets the header click, as fzf does when an action changes the header.</summary>
    public void ForgetHeader() => ClickHeader(0, 0);

    /// <summary>Forgets the footer click, as fzf does when an action changes the footer.</summary>
    public void ForgetFooter() => ClickFooter(0, 0);
}
