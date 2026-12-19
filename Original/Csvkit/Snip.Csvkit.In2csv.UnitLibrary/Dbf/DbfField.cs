namespace Snip.Csvkit.In2csv.Dbf;

/// <summary>One field descriptor of a dBASE header (dbfread's <c>DBFField</c>).</summary>
/// <param name="Name">The field's name, decoded.</param>
/// <param name="Type">The field's type letter.</param>
/// <param name="Length">The field's width in bytes; a character field's high byte comes from its decimal count.</param>
internal sealed record DbfField(string Name, char Type, int Length);
