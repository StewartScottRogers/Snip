using System.Globalization;
using System.Text;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// The variables fzf 0.76.0 sets in every child process on top of its own environment, in fzf's
/// order, translated from <c>environImpl</c> in <c>src/terminal.go</c> (MIT). <c>FZF_SOCK</c> and
/// <c>FZF_PORT</c> are never set: snip does not open <c>--listen</c>'s server (ADR-0161).
/// </summary>
public static class FzfChildEnvironment
{
    /// <summary>The largest current item, in UTF-8 bytes, that fzf exports as <c>FZF_CURRENT_ITEM</c> (<c>maxCurrentItemEnvSize</c>).</summary>
    public const int MaximumCurrentItemBytes = 64 * 1024;

    /// <summary>The variables for a child started in <paramref name="state"/>.</summary>
    /// <param name="state">The finder's state.</param>
    /// <param name="forPreview">
    /// Whether the child is the preview command, which also gets <c>LINES</c> and <c>COLUMNS</c> set to the preview window's size.
    /// </param>
    /// <param name="info">For <c>execute</c> started with an info text, <c>FZF_INFO</c> last; empty for none.</param>
    /// <returns>The variables, in the order fzf appends them.</returns>
    public static IReadOnlyList<KeyValuePair<string, string>> For(FzfEnvironmentState state, bool forPreview, string info = "")
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(info);
        List<KeyValuePair<string, string>> variables = [];
        AddInputAndLabels(variables, state);
        AddViewSettings(variables, state);
        AddCounts(variables, state);
        AddClicks(variables, state);
        AddPreview(variables, state.Preview, forPreview);
        AddIf(variables, info.Length > 0, "FZF_INFO", info);
        return variables;
    }

    private static void AddInputAndLabels(List<KeyValuePair<string, string>> variables, FzfEnvironmentState state)
    {
        long idleMilliseconds = (long)state.IdleTime.TotalMilliseconds;
        Add(variables, "FZF_QUERY", state.Query);
        Add(variables, "FZF_ACTION", state.Action);
        Add(variables, "FZF_KEY", state.Key);
        Add(variables, "FZF_IDLE_TIME", Number(idleMilliseconds / 1000));
        Add(variables, "FZF_IDLE_TIME_MS", Number(idleMilliseconds));
        Add(variables, "FZF_PROMPT", state.Prompt);
        Add(variables, "FZF_GHOST", state.Ghost);
        Add(variables, "FZF_POINTER", state.Pointer);
        Add(variables, "FZF_PREVIEW_LABEL", state.PreviewLabel);
        Add(variables, "FZF_BORDER_LABEL", state.BorderLabel);
        Add(variables, "FZF_LIST_LABEL", state.ListLabel);
        Add(variables, "FZF_INPUT_LABEL", state.InputLabel);
        Add(variables, "FZF_HEADER_LABEL", state.HeaderLabel);
    }

    private static void AddViewSettings(List<KeyValuePair<string, string>> variables, FzfEnvironmentState state)
    {
        Add(variables, "FZF_DIRECTION", state.IsDefaultLayout ? "up" : "down");
        AddIf(variables, state.Nth.Length > 0, "FZF_NTH", state.Nth);
        AddIf(variables, state.WithNth.Length > 0, "FZF_WITH_NTH", state.WithNth);
        AddIf(variables, state.Raw, "FZF_RAW", state.CurrentItemMatches ? "1" : "0");
        AddIf(variables, state.Wrap, "FZF_WRAP", state.WrapWord ? "word" : "char");
        string inputState = state.InputHidden ? "hidden" : state.InputDisabled ? "disabled" : "enabled";
        Add(variables, "FZF_INPUT_STATE", inputState);
    }

    private static void AddCounts(List<KeyValuePair<string, string>> variables, FzfEnvironmentState state)
    {
        Add(variables, "FZF_TOTAL_COUNT", Number(state.TotalCount));
        Add(variables, "FZF_MATCH_COUNT", Number(state.MatchCount));
        Add(variables, "FZF_SELECT_COUNT", Number(state.SelectCount));
        Add(variables, "FZF_LINES", Number(state.Lines));
        Add(variables, "FZF_COLUMNS", Number(state.Columns));
        Add(variables, "FZF_POS", Number(state.Position));
        if (state.CurrentItem is { } item && !item.Contains('\0', StringComparison.Ordinal) && Encoding.UTF8.GetByteCount(item) <= MaximumCurrentItemBytes)
        {
            Add(variables, "FZF_CURRENT_ITEM", item);
        }
    }

    private static void AddClicks(List<KeyValuePair<string, string>> variables, FzfEnvironmentState state)
    {
        Add(variables, "FZF_CLICK_HEADER_LINE", Number(state.ClickHeaderLine));
        Add(variables, "FZF_CLICK_HEADER_COLUMN", Number(state.ClickHeaderColumn));
        Add(variables, "FZF_CLICK_FOOTER_LINE", Number(state.ClickFooterLine));
        Add(variables, "FZF_CLICK_FOOTER_COLUMN", Number(state.ClickFooterColumn));
        if (state.ClickHeaderWord is not null)
        {
            Add(variables, "FZF_CLICK_HEADER_WORD", state.ClickHeaderWord);
            Add(variables, "FZF_CLICK_HEADER_NTH", state.ClickHeaderNth);
        }

        AddIf(variables, state.ClickFooterWord is not null, "FZF_CLICK_FOOTER_WORD", state.ClickFooterWord!);
    }

    private static void AddPreview(List<KeyValuePair<string, string>> variables, FzfPreviewArea? preview, bool forPreview)
    {
        if (preview is null || preview.Lines <= 0)
        {
            return;
        }

        AddIf(variables, forPreview, "LINES", Number(preview.Lines));
        AddIf(variables, forPreview, "COLUMNS", Number(preview.Columns));
        Add(variables, "FZF_PREVIEW_LINES", Number(preview.Lines));
        Add(variables, "FZF_PREVIEW_COLUMNS", Number(preview.Columns));
        Add(variables, "FZF_PREVIEW_TOP", Number(preview.Top));
        Add(variables, "FZF_PREVIEW_LEFT", Number(preview.Left));
    }

    private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

    private static void Add(List<KeyValuePair<string, string>> variables, string name, string value) => variables.Add(new(name, value));

    private static void AddIf(List<KeyValuePair<string, string>> variables, bool condition, string name, string value)
    {
        if (condition)
        {
            Add(variables, name, value);
        }
    }
}
