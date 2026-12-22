namespace Snip.TerminalDevices;

/// <summary>The size a terminal device reports, in character cells.</summary>
/// <param name="Columns">The number of columns, the width.</param>
/// <param name="Rows">The number of rows, the height.</param>
public readonly record struct TerminalDeviceSize(int Columns, int Rows);
