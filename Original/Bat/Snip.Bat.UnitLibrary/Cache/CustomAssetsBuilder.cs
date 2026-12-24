using System.Text;
using Snip.Bat.Syntax.Definitions;
using Snip.Bat.Syntax.Selection.Catalogue;
using Snip.Bat.Themes.Engine;
using Snip.Bat.Themes.Selection;
using Snip.Bat.UserFiles;

namespace Snip.Bat.Cache;

/// <summary><c>cache --build</c>, bat's src/assets/build_assets.rs with a cache file of Snip's own (ADR-0355). Everything is read and
/// checked first; the file is then written under a new name and moved into place, so a build that fails leaves the old cache as it was.</summary>
/// <param name="files">The disk.</param>
/// <param name="progress">Where the progress goes.</param>
internal sealed class CustomAssetsBuilder(IBatUserFiles files, TextWriter progress)
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private int characters;

    /// <summary>Whether a source directory holds anything to build from, which is what makes bat build by itself.</summary>
    /// <param name="files">The disk.</param>
    /// <param name="source">The directory with <c>syntaxes</c> and <c>themes</c>.</param>
    /// <returns><see langword="true"/> when there is a syntax or theme file, or a folder that cannot be read through.</returns>
    public static bool HasSources(IBatUserFiles files, string source) =>
        HasAny(FindSyntaxes(files, source)) || HasAny(FindThemes(files, source));

    /// <summary>Builds the cache.</summary>
    /// <param name="source">The directory with <c>syntaxes</c> and <c>themes</c>.</param>
    /// <param name="target">The cache directory.</param>
    /// <param name="blank">Whether the built-in syntaxes and themes are left out.</param>
    /// <exception cref="BatErrorException">A syntax is refused, or the file cannot be written.</exception>
    public void Build(string source, string target, bool blank)
    {
        List<CustomAsset> themes = ReadThemes(source);
        List<CustomAsset> syntaxes = ReadSyntaxes(source, blank);
        Save(CustomAssetsFormat.Write(new CustomAssets(blank, themes, syntaxes)), target);
    }

    private static bool HasAny(BatSourceFiles found) => found.Paths.Count > 0 || found.Error is not null;

    // As in bat, the syntaxes are read in order of name and the themes in the order the disk gives, which decides what a bad one leaves out.
    private static BatSourceFiles FindSyntaxes(IBatUserFiles files, string source) =>
        files.FindBelow(Path.Combine(source, "syntaxes"), ".sublime-syntax", StringComparison.Ordinal, inNameOrder: true);

    private static BatSourceFiles FindThemes(IBatUserFiles files, string source) =>
        files.FindBelow(Path.Combine(source, "themes"), ".tmTheme", StringComparison.OrdinalIgnoreCase, inNameOrder: false);

    private List<CustomAsset> ReadThemes(string source)
    {
        BatSourceFiles found = FindThemes(files, source);
        if (!found.Exists)
        {
            WriteLine($"No themes were found in '{found.Directory}', using the default set");
            return [];
        }

        Dictionary<string, string> themes = new(StringComparer.Ordinal);
        string? problem = found.Error ?? ReadThemes(found.Paths, themes);
        if (problem is not null)
        {
            WriteLine($"Failed to load one or more themes from '{found.Directory}' (reason: '{problem}')");
        }

        return [.. themes.Select(theme => new CustomAsset(theme.Key, theme.Value))];
    }

    // As in bat, the first theme that cannot be read ends the reading, and the build goes on with those before it.
    private string? ReadThemes(IReadOnlyList<string> paths, Dictionary<string, string> themes)
    {
        foreach (string path in paths)
        {
            if (ReadTheme(path, out string text) is string problem)
            {
                return problem;
            }

            themes[Path.GetFileNameWithoutExtension(path)] = text;
        }

        return null;
    }

    private string? ReadTheme(string path, out string text)
    {
        string? problem = ReadText(path, out text);
        if (problem is not null || !CustomAssets.IsPrintable(Path.GetFileName(path)))
        {
            return problem ?? "the name of a theme holds a control character";
        }

        try
        {
            using StringReader reader = new(text);
            _ = ThemeReader.Read(reader);
            return null;
        }
        catch (ThemeReadException refused)
        {
            return refused.InnerException is null ? "Invalid syntax theme" : "Invalid syntax theme settings";
        }
    }

    private List<CustomAsset> ReadSyntaxes(string source, bool blank)
    {
        BatSourceFiles found = FindSyntaxes(files, source);
        if (!found.Exists)
        {
            WriteLine($"No syntaxes were found in '{found.Directory}', using the default set.");
        }

        if (found.Error is not null)
        {
            throw new BatErrorException(found.Error);
        }

        List<CustomAsset> assets = [];
        List<SyntaxDefinition> syntaxes = [];
        foreach (string path in found.Paths)
        {
            (SyntaxDefinition syntax, string text) = ReadSyntax(path);
            syntaxes.Add(syntax);
            assets.Add(new CustomAsset(syntax.Name, text));
        }

        ReportUnresolvedReferences(syntaxes, blank);
        return assets;
    }

    private (SyntaxDefinition Syntax, string Text) ReadSyntax(string path)
    {
        string? problem = ReadText(path, out string text);
        try
        {
            return problem is null
                ? (CustomSyntaxText.Load(text, Path.GetFileNameWithoutExtension(path)), text)
                : throw new BatErrorException($"{path}: error reading a file: {problem}");
        }
        catch (SyntaxDefinitionException refused)
        {
            throw new BatErrorException($"{path}: {TerminalTextSanitizer.Sanitize(refused.Message)}");
        }
    }

    private void ReportUnresolvedReferences(List<SyntaxDefinition> syntaxes, bool blank)
    {
        if (syntaxes.Count == 0)
        {
            return;
        }

        IReadOnlyList<SyntaxDefinition> others = blank ? [SyntaxCatalogue.LoadPlainText()] : BatAssets.BuiltIn.Catalogue.Syntaxes;
        IReadOnlyList<string> unresolved = UnresolvedReferences.Describe(syntaxes, [.. others, .. syntaxes]);
        if (unresolved.Count > 0)
        {
            WriteLine("Some referenced contexts could not be found!");
            foreach (string reference in unresolved)
            {
                WriteLine("- " + TerminalTextSanitizer.Sanitize(reference));
            }
        }
    }

    private string? ReadText(string path, out string text)
    {
        text = string.Empty;
        BatFileContents contents = files.ReadStart(path, SyntaxDefinitionLimits.LargestFile + 1);
        if (contents.Bytes is null)
        {
            return contents.Error;
        }

        if (contents.Bytes.Length > SyntaxDefinitionLimits.LargestFile)
        {
            return $"the file is larger than {SyntaxDefinitionLimits.LargestFile} bytes";
        }

        try
        {
            text = StrictUtf8.GetString(contents.Bytes).TrimStart('\ufeff');
        }
        catch (DecoderFallbackException)
        {
            return "stream did not contain valid UTF-8";
        }

        characters += text.Length;
        return characters > CustomAssets.MostCharacters ? $"the syntaxes and themes come to more than {CustomAssets.MostCharacters} characters" : null;
    }

    private void Save(byte[] contents, string target)
    {
        CustomAssetsFile file = new(files, target);
        if (file.FindReasonToKeep() is string reason)
        {
            throw new BatErrorException($"Could not replace '{file.FullName}': {reason}");
        }

        _ = files.CreateDirectory(target); // As in bat, a directory that cannot be made shows in the next step.
        string written = $"{file.FullName}.{Path.GetRandomFileName()}";
        progress.Write($"Writing theme set to {file.FullName} ... ");
        ThrowIf(files.WriteNew(written, contents), $"Could not save theme set to {file.FullName}");
        WriteLine("okay");
        WriteLine($"Writing syntax set to {file.FullName} ... okay");
        progress.Write($"Writing metadata to folder {target} ... ");
        string? error = files.MoveOver(written, file.FullName);
        if (error is not null)
        {
            _ = files.DeleteFile(written);
        }

        ThrowIf(error, $"Could not save metadata to {file.FullName}");
        WriteLine("okay");
    }

    private static void ThrowIf(string? error, string message)
    {
        if (error is not null)
        {
            throw new BatErrorException(message);
        }
    }

    private void WriteLine(string text) => progress.Write(text + "\n");
}
