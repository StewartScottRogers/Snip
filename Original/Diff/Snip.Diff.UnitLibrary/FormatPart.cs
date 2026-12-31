namespace Snip.Diff;

/// <summary>What the parts of a group or line format are written from and to.</summary>
internal interface IFormatScope
{
    /// <summary>The number a letter stands for.</summary>
    /// <param name="letter">The letter.</param>
    /// <returns>The number.</returns>
    long Value(char letter);

    /// <summary>Writes bytes of the format itself.</summary>
    /// <param name="bytes">The bytes.</param>
    void WriteText(ReadOnlySpan<byte> bytes);

    /// <summary>Writes a number as a conversion asks.</summary>
    /// <param name="spec">The conversion.</param>
    /// <param name="letter">The letter whose number is written.</param>
    void WriteNumber(PrintfSpec spec, char letter);

}

/// <summary>What a group format is written from.</summary>
internal interface IGroupScope : IFormatScope
{
    /// <summary>Writes lines of the group, as <c>%&lt;</c>, <c>%&gt;</c> and <c>%=</c>.</summary>
    /// <param name="which">The character after the <c>%</c>.</param>
    void WriteLines(char which);
}

/// <summary>What a line format is written from.</summary>
internal interface ILineScope : IFormatScope
{
    /// <summary>Writes the line's contents, as <c>%l</c> and <c>%L</c>.</summary>
    /// <param name="withNewline">Whether its newline is written too.</param>
    void WriteContents(bool withNewline);
}

/// <summary>One piece of a parsed group or line format.</summary>
internal abstract record FormatPart
{
    /// <summary>Writes the piece.</summary>
    /// <param name="scope">The group or line it is written for.</param>
    public abstract void Write(IFormatScope scope);

    /// <summary>Writes pieces in order.</summary>
    /// <param name="parts">The pieces.</param>
    /// <param name="scope">The group or line they are written for.</param>
    public static void Write(IReadOnlyList<FormatPart> parts, IFormatScope scope)
    {
        foreach (FormatPart part in parts)
        {
            part.Write(scope);
        }
    }
}

/// <summary>Bytes written as they are.</summary>
/// <param name="Bytes">The bytes.</param>
internal sealed record TextPart(byte[] Bytes) : FormatPart
{
    /// <inheritdoc/>
    public override void Write(IFormatScope scope) => scope.WriteText(Bytes);
}

/// <summary>A number written by a <c>printf</c> conversion.</summary>
/// <param name="Spec">The conversion.</param>
/// <param name="Letter">The letter whose number it is.</param>
internal sealed record NumberPart(PrintfSpec Spec, char Letter) : FormatPart
{
    /// <inheritdoc/>
    public override void Write(IFormatScope scope) => scope.WriteNumber(Spec, Letter);
}

/// <summary>Lines of a group.</summary>
/// <param name="Which"><c>&lt;</c>, <c>&gt;</c> or <c>=</c>.</param>
internal sealed record LinesPart(char Which) : FormatPart
{
    /// <inheritdoc/>
    public override void Write(IFormatScope scope) => ((IGroupScope)scope).WriteLines(Which);
}

/// <summary>A line's contents.</summary>
/// <param name="WithNewline">Whether its newline is written too.</param>
internal sealed record ContentsPart(bool WithNewline) : FormatPart
{
    /// <inheritdoc/>
    public override void Write(IFormatScope scope) => ((ILineScope)scope).WriteContents(WithNewline);
}

/// <summary>A side of a condition: a number, or the letter that stands for one.</summary>
/// <param name="Number">The number, when there is no letter.</param>
/// <param name="Letter">The letter, or NUL.</param>
internal readonly record struct FormatOperand(long Number, char Letter)
{
    /// <summary>The number the operand stands for.</summary>
    /// <param name="scope">Gives a letter's number.</param>
    /// <returns>The number.</returns>
    public long In(IFormatScope scope) => Letter == '\0' ? Number : scope.Value(Letter);
}

/// <summary><c>%(A=B?T:E)</c>: one of two formats, by whether two numbers are equal.</summary>
/// <param name="Left">A.</param>
/// <param name="Right">B.</param>
/// <param name="Then">T.</param>
/// <param name="Else">E.</param>
internal sealed record ConditionalPart(
    FormatOperand Left,
    FormatOperand Right,
    IReadOnlyList<FormatPart> Then,
    IReadOnlyList<FormatPart> Else) : FormatPart
{
    /// <inheritdoc/>
    public override void Write(IFormatScope scope) => Write(Left.In(scope) == Right.In(scope) ? Then : Else, scope);
}
