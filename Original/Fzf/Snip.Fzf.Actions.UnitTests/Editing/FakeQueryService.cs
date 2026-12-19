using System.Text;
using Snip.Fzf.Session.Editing;

namespace Snip.Fzf.Actions.Editing;

/// <summary>A query service over a real editor that records the exits the actions ask for.</summary>
internal sealed class FakeQueryService : IFzfQueryService
{
    public FakeQueryService(string query)
    {
        Editor = new FzfQueryEditor(query, wordSeparator: null);
        SearchInput = new FzfSearchInput(Editor);
    }

    public FzfQueryEditor Editor { get; }

    public FzfSearchInput SearchInput { get; }

    public string? CurrentItemText { get; set; }

    public Rune PressedCharacter { get; set; }

    public int QuitRequests { get; private set; }

    public int PrintQueryRequests { get; private set; }

    public void RequestQuit() => QuitRequests++;

    public void RequestPrintQuery() => PrintQueryRequests++;
}
