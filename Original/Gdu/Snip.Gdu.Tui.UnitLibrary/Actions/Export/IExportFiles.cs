namespace Snip.Gdu.Tui.Actions.Export;

/// <summary>Where the UI's export goes.</summary>
internal interface IExportFiles
{
    /// <summary>Writes the export as the whole content of the file at a path, creating or overwriting it.</summary>
    /// <param name="path">The path as typed; a relative one lies in the working directory.</param>
    /// <param name="export">The content.</param>
    /// <returns>gdu's error message, or <see langword="null"/> when it was written.</returns>
    string? Write(string path, ReadOnlyMemory<byte> export);
}
