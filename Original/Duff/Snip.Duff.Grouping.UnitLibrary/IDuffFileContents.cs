namespace Snip.Duff.Grouping;

/// <summary>The seam duff's grouping reads file contents through.</summary>
public interface IDuffFileContents
{
    /// <summary>Opens a file for reading from its start.</summary>
    /// <param name="path">The path of the file, as its <see cref="DuffFileEntry"/> holds it.</param>
    /// <returns>A readable stream the caller disposes.</returns>
    /// <exception cref="IOException">The file cannot be opened.</exception>
    /// <exception cref="UnauthorizedAccessException">The file may not be read.</exception>
    Stream OpenRead(string path);
}
