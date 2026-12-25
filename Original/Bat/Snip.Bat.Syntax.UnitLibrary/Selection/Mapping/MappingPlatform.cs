namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>The operating systems for which bat compiles in different builtin syntax mapping rules.</summary>
[Flags]
public enum MappingPlatform
{
    /// <summary>No operating system.</summary>
    None = 0,

    /// <summary>Windows: bat's <c>common</c> rules alone.</summary>
    Windows = 1,

    /// <summary>Linux: the <c>common</c>, <c>unix-family</c> and <c>linux</c> rules.</summary>
    Linux = 2,

    /// <summary>macOS: the <c>common</c>, <c>unix-family</c> and <c>bsd-family</c> rules.</summary>
    MacOS = 4,
}
