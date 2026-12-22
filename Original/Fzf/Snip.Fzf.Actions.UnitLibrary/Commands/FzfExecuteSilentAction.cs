namespace Snip.Fzf.Actions.Commands;

/// <summary><c>execute-silent(CMD)</c>: runs a command without the terminal, its output thrown away.</summary>
internal sealed class FzfExecuteSilentAction() : FzfExecutingAction("execute-silent", isSilent: true, forcePlus: false);
