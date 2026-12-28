namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>What is at a path, without following a link there.</summary>
/// <param name="Type">What it is.</param>
/// <param name="Permissions">Its permission bits, of 0o777.</param>
/// <param name="TypeText">Go's words for the type of what is none of the other three, such as <c>p---------</c>.</param>
internal sealed record TrashEntry(TrashEntryType Type, int Permissions, string TypeText = "");
