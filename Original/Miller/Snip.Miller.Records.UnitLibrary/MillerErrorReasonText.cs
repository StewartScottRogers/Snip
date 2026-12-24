using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Snip.Miller.Records;

/// <summary>
/// The interpolated text <see cref="MillerError.Because(MillerErrorReasonText)"/> takes. Nothing in it is worked out where the run keeps no
/// reasons. A <see cref="MillerValue"/> in it is written as Go's <c>StringMaybeQuoted</c> writes it: a string between quotes, with nothing in
/// it escaped, and any other value as it prints.
/// </summary>
[InterpolatedStringHandler]
public readonly ref struct MillerErrorReasonText
{
    private const string AbsentText = "(absent)";

    private readonly StringBuilder? text;

    /// <summary>Initializes a new instance of the <see cref="MillerErrorReasonText"/> struct, as the compiler does for an interpolated string.</summary>
    /// <param name="literalLength">How many characters stand between the holes.</param>
    /// <param name="formattedCount">How many holes there are.</param>
    /// <param name="isKept">Whether the run keeps reasons, so that the text is worked out.</param>
    public MillerErrorReasonText(int literalLength, int formattedCount, out bool isKept)
    {
        isKept = MillerErrorReasons.AreKeptHere;
        this.text = isKept ? new StringBuilder(literalLength + formattedCount) : null;
    }

    /// <summary>Gives a value's text as it stands in a reason.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    internal static string Of(MillerValue value) => value.Kind switch
    {
        MillerValueKind.String or MillerValueKind.Empty => "\"" + value.OutputText + "\"",
        MillerValueKind.Absent => AbsentText,
        _ => MillerValueString.Of(value),
    };

    /// <summary>Adds the text between two holes.</summary>
    /// <param name="literal">The text.</param>
    public void AppendLiteral(string literal) => this.text!.Append(literal);

    /// <summary>Adds a value, a string between quotes.</summary>
    /// <param name="value">The value.</param>
    public void AppendFormatted(MillerValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.text!.Append(Of(value));
    }

    /// <summary>Adds text as it is, such as a function's or a type's name.</summary>
    /// <param name="name">The text.</param>
    public void AppendFormatted(string name) => this.text!.Append(name);

    /// <summary>Adds a whole number in decimal.</summary>
    /// <param name="number">The number.</param>
    public void AppendFormatted(long number) => this.text!.Append(number.ToString(CultureInfo.InvariantCulture));

    /// <summary>Gives the text, or <see langword="null"/> where the run keeps no reasons.</summary>
    /// <returns>The text.</returns>
    internal string? ToText() => this.text?.ToString();
}
