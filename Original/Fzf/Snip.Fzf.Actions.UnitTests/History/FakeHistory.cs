namespace Snip.Fzf.Actions.History;

/// <summary>History entries walked as fzf 0.76.0's <c>src/history.go</c> walks them, the query being typed last; <see langword="null"/> entries stand for no <c>--history</c>.</summary>
internal sealed class FakeHistory(params string[]? entries) : IFzfHistoryService
{
    private readonly string[]? lines = entries is null ? null : [.. entries, string.Empty];
    private int position = entries?.Length ?? 0;

    public string? StepBack(string query) => Step(query, -1);

    public string? StepForward(string query) => Step(query, 1);

    private string? Step(string query, int offset)
    {
        if (lines is null)
        {
            return null;
        }

        lines[position] = query;
        position = Math.Clamp(position + offset, 0, lines.Length - 1);
        return lines[position];
    }
}
