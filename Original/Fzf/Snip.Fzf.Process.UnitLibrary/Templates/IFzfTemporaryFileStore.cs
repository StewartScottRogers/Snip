namespace Snip.Fzf.Process.Templates;

/// <summary>Where the <c>f</c> flag (<c>{+f}</c>, <c>{nf}</c>) writes its values: fzf's <c>WriteTemporaryFile</c> and <c>removeFiles</c>.</summary>
public interface IFzfTemporaryFileStore
{
    /// <summary>Writes <paramref name="content"/> to a new temporary file.</summary>
    /// <param name="content">The file's text.</param>
    /// <returns>The file's path, or an empty string when it could not be created (fzf then inserts nothing).</returns>
    string Create(string content);

    /// <summary>Deletes a file <see cref="Create"/> made, ignoring any failure as fzf does.</summary>
    /// <param name="path">The file's path.</param>
    void Delete(string path);
}
