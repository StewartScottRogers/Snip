namespace Snip.Bat.Syntax.Definitions;

/// <summary>How much one .sublime-syntax file may ask for before it is refused, so that a file from anywhere can neither
/// exhaust the stack or the memory nor take for ever to load. Each is several times what the largest bundled syntax needs (ADR-0355).</summary>
public static class SyntaxDefinitionLimits
{
    /// <summary>The largest file, in bytes. The largest bundled one has 201,893.</summary>
    public const int LargestFile = 2 * 1024 * 1024;

    /// <summary>How deep YAML collections may nest.</summary>
    internal const int DeepestYaml = 100;

    /// <summary>How many lines one quoted scalar or flow collection may go on over.</summary>
    internal const int MostContinuationLines = 1000;

    /// <summary>How deep contexts written inside a context may nest. The bundled ones reach 6.</summary>
    internal const int DeepestInlineContext = 50;

    /// <summary>How many context items a definition may hold, one an alias repeats counted each time. The bundled ones reach 1,130.</summary>
    internal const int MostContextItems = 50_000;

    /// <summary>How many characters the values and the patterns of a definition may come to, repeated ones counted each time. The bundled ones reach 119,990.</summary>
    internal const int MostCharacters = 2 * 1024 * 1024;

    /// <summary>The longest pattern, in characters, its variables written out. The bundled ones reach 28,773.</summary>
    internal const int LongestPattern = 128 * 1024;

    /// <summary>How deep groups and character classes may nest in a pattern. The bundled ones reach 24.</summary>
    internal const int DeepestPattern = 100;

    /// <summary>How deep variables may refer to other variables.</summary>
    internal const int DeepestVariable = 100;
}
