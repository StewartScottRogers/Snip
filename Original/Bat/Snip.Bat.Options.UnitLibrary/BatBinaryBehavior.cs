namespace Snip.Bat.Options;

/// <summary>How bat treats binary content, the value of --binary.</summary>
public enum BatBinaryBehavior
{
    /// <summary>Print no binary content (the default).</summary>
    NoPrinting,
    /// <summary>Treat binary content as text.</summary>
    AsText,
}
