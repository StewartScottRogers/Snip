using Snip.Bat.Decorations.Style;
using Snip.Bat.Options;
using Snip.Bat.Themes.Selection;

namespace Snip.Bat;

/// <summary>One input bat prints: a file, or standard input, with the name <c>--file-name</c> gives it
/// (src/bin/bat/input.rs and src/input.rs).</summary>
/// <param name="FilePath">The file's path as given, or <see langword="null"/> for standard input.</param>
/// <param name="ProvidedName">The <c>--file-name</c> given for it, or <see langword="null"/>.</param>
internal sealed record BatInput(string? FilePath, string? ProvidedName)
{
    private const string StandardInputName = "STDIN";

    private const string MadeInputName = "READER";

    /// <summary>Gets the content of an input bat makes itself (its help, a theme sample), or <see langword="null"/> for
    /// a file or standard input.</summary>
    public string? Text { get; private init; }

    /// <summary>Gets what the terminal title calls the input: the provided name, else the file's path, <c>STDIN</c>, or
    /// <c>READER</c> for an input bat makes itself.</summary>
    public string Title => ProvidedName ?? FilePath ?? (Text is null ? StandardInputName : MadeInputName);

    /// <summary>Gets the name bat matches syntax mapping rules against: the provided name, else the file's path.</summary>
    public string? PathForSyntax => ProvidedName ?? FilePath;

    /// <summary>An input bat makes itself.</summary>
    /// <param name="text">Its content.</param>
    /// <returns>The input.</returns>
    public static BatInput FromText(string text) => new(null, null) { Text = text };

    /// <summary>Lists the inputs as bat's <c>App::inputs</c> does: standard input with no FILE, else each FILE
    /// (<c>-</c> for standard input), the <c>--file-name</c> values given to them in order.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The inputs.</returns>
    /// <exception cref="BatErrorException">FILE arguments and <c>--file-name</c> values differ in number.</exception>
    public static IReadOnlyList<BatInput> FromOptions(BatOptions options)
    {
        IList<string> names = options.FileNames;
        if (options.Files.Count == 0)
        {
            return [new BatInput(null, names.FirstOrDefault())];
        }

        if (names.Count > 0 && names.Count != options.Files.Count)
        {
            throw new BatErrorException("Must be one file name per input type.");
        }

        return [.. options.Files.Select((file, index) => new BatInput(file == "-" ? null : file, names.ElementAtOrDefault(index)))];
    }

    /// <summary>What the header and the binary warning say about the input, with the control characters of its name made visible.</summary>
    /// <param name="size">The file's size, or <see langword="null"/>.</param>
    /// <param name="content">What the input holds.</param>
    /// <returns>The description.</returns>
    public InputDescription Describe(long? size, ContentKind content)
    {
        string? given = ProvidedName ?? FilePath;
        string? name = given is null ? null : TerminalTextSanitizer.Sanitize(given);
        return name is null
            ? new InputDescription(null, StandardInputName, StandardInputName, size, content)
            : new InputDescription("File", name, $"file '{name}'", size, content);
    }
}
