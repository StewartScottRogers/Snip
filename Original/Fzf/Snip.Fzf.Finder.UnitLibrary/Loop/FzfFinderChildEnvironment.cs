using Snip.Fzf.Actions.Mouse;
using Snip.Fzf.Actions.Transform;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Query;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Reads what a child process sees of the finder as <c>FZF_*</c> variables, as fzf 0.76.0's <c>environImpl</c> does (<c>src/terminal.go</c>, MIT).</summary>
/// <param name="session">The finder's state.</param>
internal sealed class FzfFinderChildEnvironment(FzfFinderSession session) : IFzfChildEnvironmentSource
{
    /// <inheritdoc/>
    public FzfEnvironmentState ReadEnvironmentState()
    {
        FzfFinderLook look = session.Display.Look;
        IFzfPlaceholderItem? current = session.Services.Get<IFzfPlaceholderState>().CurrentItem;
        IFzfSettingsService settings = session.Services.Get<IFzfSettingsService>();
        FzfRectangle area = session.Display.Layout.Area;
        FzfEnvironmentState state = new()
        {
            Query = session.Query.Query,
            Action = session.Dispatcher.LastActionName,
            Key = session.Activity.Key,
            IdleTime = session.Activity.IdleTime,
            Prompt = look.Input.Prompt,
            Ghost = look.Input.Ghost,
            Pointer = look.List.List.Pointer,
            PreviewLabel = settings.PreviewLabel,
            BorderLabel = look.BorderLabel.Text,
            ListLabel = look.ListLabel.Text,
            InputLabel = look.SectionBorders.InputLabel.Text,
            HeaderLabel = look.SectionBorders.HeaderLabel.Text,
            IsDefaultLayout = look.Layout.Layout == FzfLayout.Default,
            Nth = settings.Nth,
            WithNth = settings.WithNth,
            Raw = look.List.Raw,
            CurrentItemMatches = current is not null && session.List.IsMatch(current.Index),
            Wrap = look.List.Wrap,
            WrapWord = look.List.WrapAtWords,
            InputHidden = look.Layout.Inputless,
            InputDisabled = session.Search.IsSearchPaused,
            TotalCount = session.Candidates.Count,
            MatchCount = session.Selection.MatchedCount,
            SelectCount = session.Selection.MarkedCount,
            Lines = area.Height,
            Columns = area.Width,
            Position = Math.Min(session.Selection.Results.Count, session.Selection.Cursor + 1),
            CurrentItem = current?.AsString(session.Options.Ansi),
            Preview = PreviewArea(),
        };
        return WithClicks(state, look);
    }

    private FzfPreviewArea? PreviewArea() => session.Display.Layout.Preview?.Content is { } window
        ? new FzfPreviewArea(window.Height, window.Width, (session.Screen.TopRow ?? 0) + window.Top, window.Left)
        : null;

    private FzfEnvironmentState WithClicks(FzfEnvironmentState state, FzfFinderLook look)
    {
        FzfSectionClicks clicks = session.Services.Get<FzfSectionClicks>();
        int tabstop = look.List.List.Tabstop;
        string[] inputLines = [.. session.Candidates.Snapshot.Header.Select(item => item.MatchText)];
        FzfHeaderText header = new(look.Header, inputLines, look.Layout.Layout, FzfFieldDelimiter.FromOption(session.Options.Delimiter), tabstop);
        FzfClickedHeaderWord? word = FzfClickedWords.InHeader(header, clicks.HeaderLine, clicks.HeaderColumn);
        return state with
        {
            ClickHeaderLine = clicks.HeaderLine,
            ClickHeaderColumn = clicks.HeaderColumn,
            ClickFooterLine = clicks.FooterLine,
            ClickFooterColumn = clicks.FooterColumn,
            ClickHeaderWord = word?.Word,
            ClickHeaderNth = word?.Nth ?? string.Empty,
            ClickFooterWord = FzfClickedWords.InFooter(look.Footer, tabstop, clicks.FooterLine, clicks.FooterColumn),
        };
    }
}
