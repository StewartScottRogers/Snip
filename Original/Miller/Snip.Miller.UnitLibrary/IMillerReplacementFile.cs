namespace Snip.Miller;

/// <summary>
/// A new file beside an original, which takes the original's place only once it is complete. Until <see cref="ReplaceOriginal"/>
/// succeeds the original is not touched; disposing an unused replacement deletes it.
/// </summary>
internal interface IMillerReplacementFile : IDisposable
{
    /// <summary>Gets where the new content is written.</summary>
    Stream Content { get; }

    /// <summary>Closes the content and moves the new file over the original.</summary>
    /// <exception cref="IOException">It could not be moved, and the original is as it was; the message is Go's (<c>rename x y: ...</c>).</exception>
    void ReplaceOriginal();
}
