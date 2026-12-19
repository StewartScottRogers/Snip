namespace Snip.Fzf.Process.Running;

/// <summary>
/// The finder's state that fzf 0.76.0 exports to every child process as <c>FZF_*</c> variables
/// (<c>environImpl</c> in <c>src/terminal.go</c>). Each property names the variable it becomes.
/// </summary>
public sealed record FzfEnvironmentState
{
    /// <summary>The query (<c>FZF_QUERY</c>).</summary>
    public string Query { get; init; } = string.Empty;

    /// <summary>The name of the last action, such as <c>execute</c> (<c>FZF_ACTION</c>).</summary>
    public string Action { get; init; } = string.Empty;

    /// <summary>The name of the last key or event, such as <c>ctrl-space</c> (<c>FZF_KEY</c>).</summary>
    public string Key { get; init; } = string.Empty;

    /// <summary>Time since the last user activity (<c>FZF_IDLE_TIME</c> in whole seconds, <c>FZF_IDLE_TIME_MS</c> in milliseconds).</summary>
    public TimeSpan IdleTime { get; init; }

    /// <summary>The prompt (<c>FZF_PROMPT</c>).</summary>
    public string Prompt { get; init; } = string.Empty;

    /// <summary>The ghost text (<c>FZF_GHOST</c>).</summary>
    public string Ghost { get; init; } = string.Empty;

    /// <summary>The pointer (<c>FZF_POINTER</c>).</summary>
    public string Pointer { get; init; } = string.Empty;

    /// <summary>The preview window's label (<c>FZF_PREVIEW_LABEL</c>).</summary>
    public string PreviewLabel { get; init; } = string.Empty;

    /// <summary>The border's label (<c>FZF_BORDER_LABEL</c>).</summary>
    public string BorderLabel { get; init; } = string.Empty;

    /// <summary>The list section's label (<c>FZF_LIST_LABEL</c>).</summary>
    public string ListLabel { get; init; } = string.Empty;

    /// <summary>The input section's label (<c>FZF_INPUT_LABEL</c>).</summary>
    public string InputLabel { get; init; } = string.Empty;

    /// <summary>The header section's label (<c>FZF_HEADER_LABEL</c>).</summary>
    public string HeaderLabel { get; init; } = string.Empty;

    /// <summary>Whether the layout is <c>default</c>, where the list grows upward (<c>FZF_DIRECTION</c> is <c>up</c>, else <c>down</c>).</summary>
    public bool IsDefaultLayout { get; init; } = true;

    /// <summary>The current <c>--nth</c> ranges as fzf prints them, empty when none (<c>FZF_NTH</c>, left out when empty).</summary>
    public string Nth { get; init; } = string.Empty;

    /// <summary>The current <c>--with-nth</c> expression, empty when none (<c>FZF_WITH_NTH</c>, left out when empty).</summary>
    public string WithNth { get; init; } = string.Empty;

    /// <summary>Whether <c>--raw</c> is on (<c>FZF_RAW</c> is exported only then).</summary>
    public bool Raw { get; init; }

    /// <summary>Whether the current item matches the query, in raw mode (<c>FZF_RAW</c> is <c>1</c>, else <c>0</c>).</summary>
    public bool CurrentItemMatches { get; init; }

    /// <summary>Whether lines wrap (<c>FZF_WRAP</c> is exported only then).</summary>
    public bool Wrap { get; init; }

    /// <summary>Whether wrapping is by word (<c>FZF_WRAP</c> is <c>word</c>, else <c>char</c>).</summary>
    public bool WrapWord { get; init; }

    /// <summary>Whether the input section is hidden (<c>FZF_INPUT_STATE</c> is <c>hidden</c>).</summary>
    public bool InputHidden { get; init; }

    /// <summary>Whether input is disabled, when it is not hidden (<c>FZF_INPUT_STATE</c> is <c>disabled</c>, else <c>enabled</c>).</summary>
    public bool InputDisabled { get; init; }

    /// <summary>The number of items read (<c>FZF_TOTAL_COUNT</c>).</summary>
    public int TotalCount { get; init; }

    /// <summary>The number of items that match (<c>FZF_MATCH_COUNT</c>).</summary>
    public int MatchCount { get; init; }

    /// <summary>The number of marked items (<c>FZF_SELECT_COUNT</c>).</summary>
    public int SelectCount { get; init; }

    /// <summary>The height of the finder's area (<c>FZF_LINES</c>).</summary>
    public int Lines { get; init; }

    /// <summary>The width of the finder's area (<c>FZF_COLUMNS</c>).</summary>
    public int Columns { get; init; }

    /// <summary>The cursor's position in the list from 1, or 0 when nothing matches (<c>FZF_POS</c>).</summary>
    public int Position { get; init; }

    /// <summary>The current item's text, or <see langword="null"/> when there is none (<c>FZF_CURRENT_ITEM</c>).</summary>
    public string? CurrentItem { get; init; }

    /// <summary>The header line last clicked, from 1, or 0 (<c>FZF_CLICK_HEADER_LINE</c>).</summary>
    public int ClickHeaderLine { get; init; }

    /// <summary>The header column last clicked, from 1, or 0 (<c>FZF_CLICK_HEADER_COLUMN</c>).</summary>
    public int ClickHeaderColumn { get; init; }

    /// <summary>The footer line last clicked, from 1, or 0 (<c>FZF_CLICK_FOOTER_LINE</c>).</summary>
    public int ClickFooterLine { get; init; }

    /// <summary>The footer column last clicked, from 1, or 0 (<c>FZF_CLICK_FOOTER_COLUMN</c>).</summary>
    public int ClickFooterColumn { get; init; }

    /// <summary>The header word clicked, or <see langword="null"/> when no word was hit (<c>FZF_CLICK_HEADER_WORD</c>).</summary>
    public string? ClickHeaderWord { get; init; }

    /// <summary>The clicked header word's field number, such as <c>3</c> or <c>4..</c> (<c>FZF_CLICK_HEADER_NTH</c>, with the word).</summary>
    public string ClickHeaderNth { get; init; } = string.Empty;

    /// <summary>The footer word clicked, or <see langword="null"/> when no word was hit (<c>FZF_CLICK_FOOTER_WORD</c>).</summary>
    public string? ClickFooterWord { get; init; }

    /// <summary>The preview window, or <see langword="null"/> when it has no lines (no <c>FZF_PREVIEW_*</c> then).</summary>
    public FzfPreviewArea? Preview { get; init; }
}
