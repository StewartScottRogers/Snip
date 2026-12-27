namespace Snip.Miller.Records;

/// <summary>
/// A value's text as mlr 6.24.0's <c>String()</c> gives it, which the verbs group, compare and split by: a scalar's own
/// output text, an absent as <c>(absent)</c>, and a map or an array as multi-line JSON, however deeply it nests (ADR-0265). A map or an array
/// that holds an absent has no text: every method here throws <see cref="MillerAbsentTextException"/> for one.
/// </summary>
public static class MillerValueString
{
    /// <summary>The most characters a .NET string holds.</summary>
    internal const long LongestText = 0x3FFFFFDF;

    /// <summary>
    /// The widest indentation in a <see cref="KeyOf"/> text, which 64 levels reach. Without a widest one, the indentation
    /// of a value nested <c>n</c> deep takes <c>2n²</c> characters.
    /// </summary>
    private const int WidestKeyIndentation = 128;

    /// <summary>Gives a value's text, for output. The text of a deep value is as long as the square of its depth.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    /// <exception cref="MillerTextTooLongException">The text is longer than a .NET string can be.</exception>
    public static string Of(MillerValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!NestedValueTextWriter.IsCollection(value))
        {
            return ScalarText(value, value.OutputText);
        }

        NestedValueTextWriter narrow = new(WidestKeyIndentation);
        narrow.Write(value);
        if (narrow.OmittedIndentation == 0)
        {
            return narrow.Text.ToString();
        }

        long length = narrow.Text.Length + narrow.OmittedIndentation;
        if (length > LongestText)
        {
            throw new MillerTextTooLongException(length);
        }

        NestedValueTextWriter full = new(int.MaxValue, (int)length);
        full.Write(value);
        return full.Text.ToString();
    }

    /// <summary>
    /// Counts the UTF-16 characters of the text <see cref="Of"/> gives, without making a text longer than the value's size
    /// calls for, however long that one would be.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The length of the text.</returns>
    public static long LengthOf(MillerValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!NestedValueTextWriter.IsCollection(value))
        {
            return ScalarText(value, value.OutputText).Length;
        }

        NestedValueTextWriter writer = new(WidestKeyIndentation);
        writer.Write(value);
        return writer.Text.Length + writer.OmittedIndentation;
    }

    /// <summary>Stops the run when a value's text would be longer than a .NET string can be, without making that text.</summary>
    /// <param name="value">The value.</param>
    /// <exception cref="MillerTextTooLongException">The text of <see cref="Of"/> would be too long.</exception>
    public static void ThrowIfTooLong(MillerValue value)
    {
        long length = LengthOf(value);
        if (length > LongestText)
        {
            throw new MillerTextTooLongException(length);
        }
    }

    /// <summary>
    /// Gives a text to group and compare values by, whose length stays in line with the value's size: the text of
    /// <see cref="Of"/>, with no line indented by more than 64 levels. Two maps or arrays compare as their full texts do,
    /// since the characters before an indentation fix how wide it is.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    public static string KeyOf(MillerValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!NestedValueTextWriter.IsCollection(value))
        {
            return ScalarText(value, value.OutputText);
        }

        NestedValueTextWriter writer = new(WidestKeyIndentation);
        writer.Write(value);
        return writer.Text.ToString();
    }

    /// <summary>
    /// Gives a text to count distinct values by, as Miller's <c>OriginalString()</c> does: that of <see cref="KeyOf"/>, but a float read
    /// from text keeps that text whatever the run's <see cref="MillerFloatOutputFormat"/>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    public static string OriginalKeyOf(MillerValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return NestedValueTextWriter.IsCollection(value) ? KeyOf(value) : ScalarText(value, value.OriginalText);
    }

    /// <summary>
    /// Counts the characters of the text <see cref="Of"/> gives, as Miller's <c>UTF8Strlen</c> of <c>OriginalString()</c> does, without
    /// making the text: a float read from text counts as it was read.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The number of code points.</returns>
    public static long CodePointLengthOf(MillerValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!NestedValueTextWriter.IsCollection(value))
        {
            return CodePointLength(ScalarText(value, value.OriginalText));
        }

        NestedValueTextWriter writer = new(WidestKeyIndentation);
        writer.Write(value);
        return CodePointLength(writer.Text.ToString()) + writer.OmittedIndentation;
    }

    private static string ScalarText(MillerValue value, string text) => value.Kind == MillerValueKind.Absent ? MillerAbsentValues.Text : text;

    private static long CodePointLength(string text) => text.EnumerateRunes().Count();
}
