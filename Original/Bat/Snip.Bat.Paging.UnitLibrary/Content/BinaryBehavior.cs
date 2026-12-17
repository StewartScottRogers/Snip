namespace Snip.Bat.Paging.Content;

/// <summary>
/// How bat treats binary content (<c>--binary</c>).
/// </summary>
public enum BinaryBehavior
{
    /// <summary>Do not print binary content when decorated (bat's default, <c>no-printing</c>).</summary>
    NoPrinting,

    /// <summary>Treat binary content as normal text (<c>as-text</c>).</summary>
    AsText,
}
