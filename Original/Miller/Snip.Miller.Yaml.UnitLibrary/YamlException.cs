// Ported to C# from decode.go of go.yaml.in/yaml/v3 v3.0.6 (Apache-2.0, Canonical Ltd), and changed. See Licences/.
using Snip.Miller.Yaml.Scanning;

namespace Snip.Miller.Yaml;

/// <summary>The text is not YAML that mlr's YAML library accepts; the message is that library's, such as <c>yaml: line 2: did not find expected key</c>.</summary>
public sealed class YamlException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="YamlException"/> class.</summary>
    public YamlException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="YamlException"/> class.</summary>
    /// <param name="message">The library's message, with its <c>yaml: </c> prefix.</param>
    public YamlException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="YamlException"/> class.</summary>
    /// <param name="message">The library's message, with its <c>yaml: </c> prefix.</param>
    /// <param name="innerException">The error behind it.</param>
    public YamlException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>An error with no place in the text: the bytes cannot be decoded, or an alias names no anchor.</summary>
    internal static YamlException WithoutLine(string problem) => new("yaml: " + problem);

    /// <summary>An error in the characters. The library numbers its lines from one.</summary>
    internal static YamlException FromScanner(YamlMark context, YamlMark position, string problem) =>
        AtLine(LineIndexOf(context, position), 1, problem);

    /// <summary>
    /// An error in the order of the tokens. The library prints the line counted from zero here, so the message names
    /// the line before the one at fault.
    /// </summary>
    internal static YamlException FromParser(YamlMark context, YamlMark position, string problem) =>
        AtLine(LineIndexOf(context, position), 0, problem);

    // The library takes a first-line mark for a missing one, so it falls back to the position and then to no line.
    private static long LineIndexOf(YamlMark context, YamlMark position) => context.Line != 0 ? context.Line : position.Line;

    private static YamlException AtLine(long lineIndex, int offset, string problem) =>
        WithoutLine(lineIndex == 0 ? problem : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"line {lineIndex + offset}: {problem}"));
}
