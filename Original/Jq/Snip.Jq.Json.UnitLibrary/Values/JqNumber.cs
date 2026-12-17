using System.Globalization;

namespace Snip.Jq.Json.Values;

/// <summary>
/// A jq number: a double, and for a number read from JSON text the literal it was read from in
/// canonical decimal form, which jq-1.8.2 prints until arithmetic replaces the number
/// (<c>1.000</c> stays <c>1.000</c>, <c>1e1000</c> becomes <c>1E+1000</c>).
/// </summary>
public sealed class JqNumber : JqValue
{
    /// <summary>Initializes a new instance of the <see cref="JqNumber"/> class for a computed number, which has no literal.</summary>
    /// <param name="value">The number.</param>
    public JqNumber(double value)
    {
        Value = value;
    }

    private JqNumber(double value, string literal)
    {
        Value = value;
        Literal = literal;
    }

    /// <summary>Gets the number as a double.</summary>
    public double Value { get; }

    /// <summary>Gets the canonical literal the number was read from, or <see langword="null"/> for a computed number, a NaN or an infinity.</summary>
    public string? Literal { get; }

    /// <inheritdoc/>
    public override JqValueKind Kind => JqValueKind.Number;

    /// <summary>
    /// Reads a JSON number literal as jq-1.8.2 does: decimal syntax with an optional sign, digits with
    /// at most one point (<c>01</c>, <c>1.</c>, <c>.5</c> and <c>+1</c> are accepted) and an optional
    /// exponent, or one of <c>nan</c>, <c>snan</c>, <c>inf</c> and <c>infinity</c> in any case.
    /// </summary>
    /// <param name="token">The literal's ASCII bytes.</param>
    /// <param name="number">The number read, or <see langword="null"/> when the token is not a number.</param>
    /// <returns><see langword="true"/> when the token is a number.</returns>
    public static bool TryParseLiteral(ReadOnlySpan<byte> token, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out JqNumber? number)
    {
        number = JqNumberLiteral.Parse(token);
        return number is not null;
    }

    internal static JqNumber FromCanonicalLiteral(string literal)
    {
        double value = double.Parse(literal, NumberStyles.Float, CultureInfo.InvariantCulture);
        return new JqNumber(value, literal);
    }
}
