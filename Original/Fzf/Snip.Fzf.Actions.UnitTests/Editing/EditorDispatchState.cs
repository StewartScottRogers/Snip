using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Session.Editing;

namespace Snip.Fzf.Actions.Editing;

/// <summary>The dispatcher's view of the query, read from the editor, as the finder will provide it.</summary>
internal sealed class EditorDispatchState(FzfQueryEditor editor) : IFzfDispatchState
{
    public string Query => editor.Text;

    public long MarksVersion => 0;
}
