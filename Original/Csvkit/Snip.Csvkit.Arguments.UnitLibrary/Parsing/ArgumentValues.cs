namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>
/// argparse's <c>Namespace</c>: each destination's value after parsing. A string, a
/// <see cref="System.Numerics.BigInteger"/>, a <see cref="bool"/>, a list of values, or <see langword="null"/>.
/// </summary>
public sealed class ArgumentValues
{
    private readonly Dictionary<string, object?> values;

    internal ArgumentValues(Dictionary<string, object?> values) => this.values = values;

    /// <summary>The value parsed for <paramref name="destination"/>.</summary>
    /// <param name="destination">The argument's <c>dest</c>.</param>
    /// <returns>The value.</returns>
    /// <exception cref="KeyNotFoundException">No argument has that destination.</exception>
    public object? this[string destination] => values[destination];

    /// <summary>Whether an argument has <paramref name="destination"/> as its <c>dest</c>.</summary>
    /// <param name="destination">The destination to look for.</param>
    /// <returns><see langword="true"/> when it has a value.</returns>
    public bool Contains(string destination) => values.ContainsKey(destination);
}
