using System.Text;

namespace Snip.Miller;

/// <summary>
/// Text on its way to standard output, or to the file <c>-I</c> rewrites, that a fatal error may still take back (ADR-0446). It is kept in pieces, one byte for each
/// character where a piece has none above U+00FF, and written piece by piece, so that writing makes no second copy of it all.
/// No surrogate pair is cut between two pieces. Every write stops a run that is cancelled, such as one that lays out a whole table.
/// </summary>
/// <param name="destination">Where the text goes.</param>
/// <param name="cancellation">The run's cancellation.</param>
internal sealed class MillerHeldText(TextWriter destination, CancellationToken cancellation) : TextWriter
{
    /// <summary>How many characters may be held before they are written although an error could still take them back.</summary>
    internal const int LargestHeldLength = 16 * 1024 * 1024;

    /// <summary>How many characters a piece has, or one fewer where the last would be the first half of a surrogate pair.</summary>
    internal const int PieceLength = 16 * 1024;

    private readonly Queue<Piece> pieces = new();
    private readonly char[] unfinished = new char[PieceLength];
    private int unfinishedLength;
    private int piecesLength;
    private bool canBeDropped = true;

    /// <summary>Gets how many characters are held.</summary>
    public int Length => this.piecesLength + this.unfinishedLength;

    /// <inheritdoc/>
    public override Encoding Encoding => destination.Encoding;

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public override void Write(char value) => this.Write(new ReadOnlySpan<char>(in value));

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public override void Write(char[] buffer, int index, int count) => this.Write(buffer.AsSpan(index, count));

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public override void Write(string? value) => this.Write(value.AsSpan());

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public override void Write(ReadOnlySpan<char> buffer)
    {
        cancellation.ThrowIfCancellationRequested();
        while (!buffer.IsEmpty)
        {
            int taken = Math.Min(buffer.Length, PieceLength - this.unfinishedLength);
            buffer[..taken].CopyTo(this.unfinished.AsSpan(this.unfinishedLength));
            this.unfinishedLength += taken;
            buffer = buffer[taken..];
            if (this.unfinishedLength == PieceLength)
            {
                this.FinishPiece();
            }
        }
    }

    /// <summary>Writes all that is held.</summary>
    public void WriteOut()
    {
        this.WritePieces();
        if (this.unfinishedLength > 0)
        {
            string last = new(this.unfinished, 0, this.unfinishedLength);
            this.unfinishedLength = 0;
            destination.Write(last);
        }
    }

    /// <summary>Writes all that is held, and from now on each piece as soon as it is finished: no error can take back what comes now.</summary>
    public void StopHolding()
    {
        this.canBeDropped = false;
        this.WriteOut();
    }

    /// <summary>Drops all that is held.</summary>
    public void Drop()
    {
        this.pieces.Clear();
        this.piecesLength = 0;
        this.unfinishedLength = 0;
    }

    private void FinishPiece()
    {
        char last = this.unfinished[^1];
        int cutPair = char.IsHighSurrogate(last) ? 1 : 0;
        Piece piece = Piece.Of(this.unfinished.AsSpan(0, PieceLength - cutPair));
        this.pieces.Enqueue(piece);
        this.piecesLength += PieceLength - cutPair;
        this.unfinished[0] = last;
        this.unfinishedLength = cutPair;
        if (!this.canBeDropped || this.Length >= LargestHeldLength)
        {
            this.WritePieces();
        }
    }

    private void WritePieces()
    {
        this.piecesLength = 0;
        while (this.pieces.TryDequeue(out Piece piece))
        {
            destination.Write(piece.Text);
        }
    }

    /// <summary>A finished piece, in the smaller of two forms that lose nothing.</summary>
    /// <param name="Narrow">The characters, one byte each, when all are at most U+00FF.</param>
    /// <param name="Wide">The characters otherwise.</param>
    private readonly record struct Piece(byte[]? Narrow, string? Wide)
    {
        /// <summary>Gets the characters.</summary>
        public string Text => this.Narrow is null ? this.Wide! : Encoding.Latin1.GetString(this.Narrow);

        /// <summary>Makes a piece.</summary>
        /// <param name="text">Its characters.</param>
        /// <returns>The piece.</returns>
        public static Piece Of(ReadOnlySpan<char> text)
        {
            if (text.ContainsAnyExceptInRange('\0', '\u00ff'))
            {
                return new Piece(null, new string(text));
            }

            byte[] narrow = new byte[text.Length];
            Encoding.Latin1.GetBytes(text, narrow);
            return new Piece(narrow, null);
        }
    }
}
