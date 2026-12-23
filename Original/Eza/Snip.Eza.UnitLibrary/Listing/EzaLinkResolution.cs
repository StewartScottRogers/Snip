using System.Diagnostics.CodeAnalysis;

namespace Snip.Eza.Listing;

/// <summary>Resolves a path's final symbolic link, for <c>--absolute=follow</c> and <c>--hyperlink</c>.</summary>
[ExcludeFromCodeCoverage(Justification = "Its link arm needs a symbolic link, which Windows test machines may not create without privileges.")]
internal static class EzaLinkResolution
{
    /// <summary>
    /// Returns the path with its final symbolic link resolved, or the path itself when it is not a link or .NET cannot
    /// resolve it: links that lead to each other, a drive's root (<c>C:\</c>), or an entry deleted since it was read.
    /// </summary>
    /// <param name="absolutePath">An absolute path.</param>
    /// <returns>The resolved path.</returns>
    public static string Resolve(string absolutePath)
    {
        try
        {
            return new FileInfo(absolutePath).ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? absolutePath;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return absolutePath;
        }
    }
}
