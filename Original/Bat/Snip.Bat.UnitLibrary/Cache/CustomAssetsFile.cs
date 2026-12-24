using Snip.Bat.UserFiles;

namespace Snip.Bat.Cache;

/// <summary>The one file Snip keeps in a cache directory. Another program's file of the same name, and a link, are never replaced or deleted.</summary>
/// <param name="files">The disk.</param>
/// <param name="directory">The cache directory.</param>
internal sealed class CustomAssetsFile(IBatUserFiles files, string directory)
{
    private const string FileName = "snip-assets.bin";
    private const string NotOurs = "it is not a cache that Snip wrote";

    /// <summary>Gets the file's path.</summary>
    public string FullName { get; } = Path.Combine(directory, FileName);

    /// <summary>Gets a value indicating whether anything has the file's name, a broken link included.</summary>
    public bool IsPresent => files.IsLink(FullName) || files.Exists(FullName);

    /// <summary>Finds why the file may not be replaced or deleted.</summary>
    /// <returns>The reason, or <see langword="null"/> when Snip wrote it or nothing is there.</returns>
    public string? FindReasonToKeep()
    {
        if (!IsPresent)
        {
            return null;
        }

        if (files.IsLink(FullName) || !files.IsFile(FullName))
        {
            return NotOurs;
        }

        BatFileContents start = files.ReadStart(FullName, CustomAssetsFormat.Mark.Length);
        return start.Bytes is null ? start.Error : CustomAssetsFormat.IsMarked(start.Bytes) ? null : NotOurs;
    }

    /// <summary>Reads the assets. A file that cannot be read or is damaged gives a warning and no assets, so that it never stops a run.</summary>
    /// <param name="error">Standard error, for the warning.</param>
    /// <returns>The assets, or <see langword="null"/> without a file that can be used.</returns>
    /// <exception cref="BatErrorException">Another version of Snip wrote the file.</exception>
    public CustomAssets? Read(TextWriter error)
    {
        if (!IsPresent)
        {
            return null;
        }

        BatFileContents contents = files.ReadStart(FullName, CustomAssetsFormat.LargestFile + 1);
        CustomAssets? assets = contents.Bytes is byte[] bytes ? Read(bytes) : null;
        if (assets is null)
        {
            BatErrorException.WriteWarning(error, $"The cache of custom syntaxes and themes '{FullName}' cannot be read ({contents.Error ?? "it is damaged"}), so only the built-in ones are used. Rebuild it with 'snip view cache --build'.");
        }

        return assets;
    }

    private CustomAssets? Read(byte[] bytes)
    {
        int? number = CustomAssetsFormat.ReadNumber(bytes);
        if (number is null || bytes.Length > CustomAssetsFormat.LargestFile)
        {
            return null;
        }

        // bat's text, with Snip's commands.
        return number == CustomAssetsFormat.Number ? CustomAssetsFormat.Read(bytes) : throw new BatErrorException(
            $"The binary caches for the user-customized syntaxes and themes in '{directory}' are not compatible with this version of snip view. "
            + "To solve this, either rebuild the cache (snip view cache --build) or remove the custom syntaxes/themes (snip view cache --clear).\n"
            + "For more information, see:\n\n  https://github.com/sharkdp/bat#adding-new-syntaxes--language-definitions");
    }
}
