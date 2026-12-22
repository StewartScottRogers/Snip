namespace Snip.Fzf.Actions.Commands;

/// <summary><c>execute(CMD)</c>: hands the terminal to a command and takes it back when the command ends.</summary>
internal sealed class FzfExecuteAction() : FzfExecutingAction("execute", isSilent: false, forcePlus: false);
