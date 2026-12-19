using System.Text;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar.Printf;

/// <summary>The text <c>printf()</c> has written so far, and whether it wrote anything at all or grew too big.</summary>
internal sealed class SqlPrintfOutput
{
    private readonly StringBuilder text = new();
    private bool written;

    /// <summary>True once a piece was too big to write.</summary>
    internal bool IsTooBig { get; private set; }

    /// <summary>Appends a piece, which may be empty; <see langword="null"/> stands for a piece too big to write.</summary>
    internal void Append(string? piece)
    {
        IsTooBig |= piece is null;
        written = true;
        text.Append(piece);
    }

    /// <summary>The text written, or NULL when nothing was or a piece was too big.</summary>
    internal SqlValue ToValue() => written && !IsTooBig ? SqlValue.FromText(text.ToString()) : SqlValue.Null;
}
