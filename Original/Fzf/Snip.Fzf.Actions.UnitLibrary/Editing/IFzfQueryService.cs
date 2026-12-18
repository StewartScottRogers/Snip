using System.Text;
using Snip.Fzf.Session.Editing;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// The finder's query as the query-editing actions see it: the editor, the search override of <c>search(...)</c>, the
/// current item, the key being handled, and the two ways an editing action ends the finder. The finder provides it in
/// the <see cref="Registry.FzfActionContext"/>.
/// </summary>
public interface IFzfQueryService
{
    /// <summary>The query being edited: its text, cursor and kill buffer.</summary>
    FzfQueryEditor Editor { get; }

    /// <summary>What the matcher searches: the query, or the text <c>search(...)</c> put in its place.</summary>
    FzfSearchInput SearchInput { get; }

    /// <summary>
    /// The current item's text as <c>replace-query</c> takes it: the text shown, after <c>--with-nth</c> and without
    /// colour codes (measured: <c>--with-nth 2</c> on <c>x apple</c> gives <c>apple</c>), or <see langword="null"/>
    /// when no item matches.
    /// </summary>
    string? CurrentItemText { get; }

    /// <summary>
    /// The character of the key event being handled, which a bare <c>put</c> types; U+0000 for a key that types none,
    /// as fzf's event carries (measured: <c>ctrl-x:trigger(a)</c> with <c>a:put</c> leaves a NUL query).
    /// </summary>
    Rune PressedCharacter { get; }

    /// <summary>Ends the finder as <c>abort</c> does, with exit code 130 (fzf's <c>reqQuit</c>).</summary>
    void RequestQuit();

    /// <summary>Ends the finder printing the query and exiting 0 (fzf's <c>reqPrintQuery</c>).</summary>
    void RequestPrintQuery();
}
