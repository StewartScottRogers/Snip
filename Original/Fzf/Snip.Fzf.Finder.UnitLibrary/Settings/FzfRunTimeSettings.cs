using Snip.Fzf.Actions.Mouse;
using Snip.Fzf.Actions.Transform;
using Snip.Fzf.Filter;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Finder.Preview;
using Snip.Fzf.Options;

namespace Snip.Fzf.Finder.Settings;

/// <summary>
/// The settings the <c>change-*</c> actions set, kept where the finder already reads them: the look, the candidates and the
/// search (fzf 0.76.0's <c>src/terminal.go</c> and <c>src/core.go</c>, MIT).
/// </summary>
/// <param name="session">The finder's state.</param>
internal sealed class FzfRunTimeSettings(FzfFinderSession session) : IFzfSettingsService
{
    /// <inheritdoc/>
    public string Prompt
    {
        get => Look.Input.Prompt;
        set => Look = Look with { Input = Look.Input with { Prompt = value } };
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> Header
    {
        get => Look.Header;
        set
        {
            Look = Look with { Header = value, Layout = Look.Layout with { HeaderTextLines = value.Count } };
            session.Services.Get<FzfSectionClicks>().ForgetHeader();
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> Footer
    {
        get => Look.Footer;
        set
        {
            Look = Look with { Footer = value, Layout = Look.Layout with { FooterLines = value.Count } };
            session.Services.Get<FzfSectionClicks>().ForgetFooter();
        }
    }

    /// <inheritdoc/>
    public int HeaderLines
    {
        get => session.Candidates.Settings.HeaderLines;
        set
        {
            session.Candidates.Change(session.Candidates.Settings with { HeaderLines = value });
            Look = Look with { Layout = Look.Layout with { HeaderLines = value } };
            session.Rounds.CursorItemIndex = session.Selection.Current?.Index;
        }
    }

    /// <inheritdoc/>
    public string Ghost
    {
        get => Look.Input.Ghost;
        set => Look = Look with { Input = Look.Input with { Ghost = value } };
    }

    /// <inheritdoc/>
    public string Pointer
    {
        get => Look.List.List.Pointer;

        // fzf 0.76.0 draws the other lines with blanks from then on, not with the --gutter (measured).
        set => Look = Look with { List = Look.List with { List = Look.List.List with { Pointer = value, Gutter = " " } } };
    }

    /// <inheritdoc/>
    public string InfoCommand { get; set; } = session.Options.InteractiveSettings.GetValueOrDefault("info-command") ?? string.Empty;

    /// <inheritdoc/>
    public string Nth
    {
        get => FzfNthText.Of(session.Search.Nth);
        set => session.Search.Nth = value.Length == 0 ? [] : FzfFieldExpressions.ParseRanges(value);
    }

    /// <inheritdoc/>
    public string InitialNth { get; } = FzfNthText.Of(session.Options.Nth);

    /// <inheritdoc/>
    public string WithNth
    {
        get;
        set
        {
            field = value;
            FzfFieldSelection selection = new(value, FzfFieldExpressions.TryParseRanges(value));
            session.Candidates.Change(session.Candidates.Settings with
            {
                WithNth = selection.Ranges ?? [],
                WithNthTemplate = FzfFieldTemplate.FromSelection(selection),
            });
            session.Rounds.DropsUnmatchedMarks = true;
        }
    } = WithNthOf(session.Options);

    /// <inheritdoc/>
    public string InitialWithNth { get; } = WithNthOf(session.Options);

    /// <inheritdoc/>
    public string BorderLabel
    {
        get => Look.BorderLabel.Text;
        set => Look = Look with { BorderLabel = Look.BorderLabel with { Text = value } };
    }

    /// <inheritdoc/>
    public string ListLabel
    {
        get => Look.ListLabel.Text;
        set => Look = Look with { ListLabel = Look.ListLabel with { Text = value } };
    }

    /// <inheritdoc/>
    public string InputLabel
    {
        get => Look.SectionBorders.InputLabel.Text;
        set => Look = Look with { SectionBorders = Look.SectionBorders with { InputLabel = Look.SectionBorders.InputLabel with { Text = value } } };
    }

    /// <inheritdoc/>
    public string HeaderLabel
    {
        get => Look.SectionBorders.HeaderLabel.Text;
        set => Look = Look with { SectionBorders = Look.SectionBorders with { HeaderLabel = Look.SectionBorders.HeaderLabel with { Text = value } } };
    }

    /// <inheritdoc/>
    public string FooterLabel
    {
        get => Look.SectionBorders.FooterLabel.Text;
        set => Look = Look with { SectionBorders = Look.SectionBorders with { FooterLabel = Look.SectionBorders.FooterLabel with { Text = value } } };
    }

    /// <inheritdoc/>
    public string PreviewLabel
    {
        get => Preview.Settings.Label;
        set => Preview.Settings = Preview.Settings with { Label = value };
    }

    private FzfFinderLook Look
    {
        get => session.Display.Look;
        set => session.Display.Look = value;
    }

    private FzfPreviewPane Preview => session.Services.Get<FzfPreviewPane>();

    private static string WithNthOf(FzfOptions options) => options.WithNth?.Expression ?? string.Empty;
}
