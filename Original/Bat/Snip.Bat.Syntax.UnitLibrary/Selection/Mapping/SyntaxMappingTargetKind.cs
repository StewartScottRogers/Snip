namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>What a syntax mapping rule does with a path its glob matches (bat's MappingTarget).</summary>
public enum SyntaxMappingTargetKind
{
    /// <summary>Highlight the path with the named syntax.</summary>
    MapTo,

    /// <summary>Highlight the path with no syntax at all.</summary>
    MapToUnknown,

    /// <summary>Use the syntax the whole file name selects, but never one chosen by the extension alone.</summary>
    MapExtensionToUnknown,
}
