namespace Snip.Eza.Metadata;

/// <summary>The timestamp eza's <c>--time</c> (<c>-m</c>, <c>-u</c>, <c>--changed</c>, <c>-U</c>) shows.</summary>
public enum TimeField
{
    /// <summary>When the contents were last modified.</summary>
    Modified,

    /// <summary>When the entry was last accessed.</summary>
    Accessed,

    /// <summary>When the entry's metadata last changed.</summary>
    Changed,

    /// <summary>When the entry was created.</summary>
    Created,
}
