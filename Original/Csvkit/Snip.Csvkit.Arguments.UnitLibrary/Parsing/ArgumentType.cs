using System.Numerics;

namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>
/// An argument's <c>type=</c>: the Python name argparse prints in <c>invalid &lt;name&gt; value</c>,
/// and the conversion, which returns <see langword="null"/> where Python's raises <c>ValueError</c>.
/// </summary>
/// <param name="Name">The type's Python <c>__name__</c>, such as <c>int</c>.</param>
/// <param name="Convert">Converts one command-line string, or returns <see langword="null"/> when it is invalid.</param>
public sealed record ArgumentType(string Name, Func<string, object?> Convert)
{
    /// <summary>Python's <c>int</c>: the value is a <see cref="BigInteger"/>.</summary>
    public static ArgumentType Int { get; } = new(
        "int",
        text => PythonText.TryParseInt(text, out BigInteger value) ? value : null);
}
