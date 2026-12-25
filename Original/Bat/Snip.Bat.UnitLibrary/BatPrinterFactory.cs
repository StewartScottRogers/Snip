using Snip.Bat.Decorations.Changes;
using Snip.Bat.Decorations.Style;
using Snip.Bat.Paging.Content;
using Snip.Bat.Syntax.Definitions;
using Snip.Bat.Syntax.Highlighting;
using Snip.Bat.Syntax.Selection.Mapping;
using Snip.Bat.Themes.Engine;
using Snip.Bat.Themes.Selection;

namespace Snip.Bat;

/// <summary>Creates the printer for one input, as bat's <c>SimplePrinter::new</c> and <c>InteractivePrinter::new</c>
/// (src/printer.rs) do: the theme and its colours, then the syntax and what follows from it.</summary>
/// <param name="settings">The run's settings.</param>
/// <param name="system">The environment.</param>
/// <param name="output">Standard output.</param>
/// <param name="error">Standard error, for the theme warnings.</param>
internal sealed class BatPrinterFactory(BatSettings settings, BatSystem system, TextWriter output, TextWriter error)
{
    private const string PlainTextSyntax = "Plain Text";
    private const string DefaultGutterCode = "38;5;238";

    private static readonly string[] OverstruckSyntaxes = ["Manpage", "Command Help"];

    /// <summary>Creates the undecorated printer. bat then checks the syntax only when <c>-l</c> (or <c>-A</c>) names one.</summary>
    /// <param name="contentType">The input's content type.</param>
    /// <returns>The printer.</returns>
    /// <exception cref="BatErrorException">The language is unknown.</exception>
    public IBatPrinter CreateSimple(ContentType? contentType)
    {
        if (settings.Language is not null && settings.Assets.Catalogue.FindByToken(settings.Language) is null)
        {
            throw new BatErrorException(SyntaxSelectionException.UnknownSyntax(settings.Language).Message);
        }

        return new SimpleBatPrinter(settings, contentType, output);
    }

    /// <summary>Creates the printer that decorates and colours.</summary>
    /// <param name="input">The input.</param>
    /// <param name="contentType">The input's content type.</param>
    /// <param name="firstLine">The input's first line, empty when the input is.</param>
    /// <param name="changes">The input's changes against the Git index, or <see langword="null"/>.</param>
    /// <returns>The printer.</returns>
    /// <exception cref="BatErrorException">The language, or the syntax a mapping names, is unknown.</exception>
    public IBatPrinter CreateDecorated(BatInput input, ContentType? contentType, byte[] firstLine, IReadOnlyDictionary<int, LineChange>? changes)
    {
        Theme theme = settings.Assets.ResolveTheme(settings.ThemeName, error);
        SyntaxDefinition? syntax = NeedsSyntax(contentType) ? SelectSyntax(input, firstLine) : null;
        LinePreparation preparation = new(
            contentType,
            StripAnsiResolver.Resolve(settings.StripAnsi, settings.Content.ShowNonprintable, syntax?.Name == PlainTextSyntax),
            OverstruckSyntaxes.Contains(syntax?.Name));
        LineHighlighter? highlighter = settings.Coloured && syntax is not null ? new LineHighlighter(settings.Assets.Linked, syntax, theme) : null;
        LinePainter painter = new(settings, theme.Settings.Colour("lineHighlight"));
        return new DecoratedBatPrinter(settings, preparation, highlighter, painter, CreateStylePrinter(input, contentType, changes, theme), output);
    }

    private StylePrinter CreateStylePrinter(BatInput input, ContentType? contentType, IReadOnlyDictionary<int, LineChange>? changes, Theme theme)
    {
        InputDescription description = input.Describe(input.FilePath is null ? null : system.Files.Size(input.FilePath), DecoratedBatPrinter.KindOf(contentType));
        LineChangeMarkers? markers = LineChangeMarkers.ForColumn(changes);
        return settings.Coloured
            ? new StylePrinter(StyleSettings(), description, markers is null ? null : new ColouredLineChangeMarkers(markers), new DecorationColours(GutterCode(theme), true), output)
            : new StylePrinter(StyleSettings(), description, markers, DecorationColours.None, output);
    }

    // Binary content shown as text counts as shown by -A, which frames it and prints its lines as bat does under --binary=as-text.
    private StyleSettings StyleSettings() => new(
        settings.Components,
        settings.TerminalWidth,
        settings.Wrapping,
        settings.Content.ShowNonprintable || settings.Content.Binary == BinaryBehavior.AsText);

    // A theme may name the terminal's own colour, which has no code; without a gutter colour bat has one of its own.
    private string? GutterCode(Theme theme) => theme.Settings.Colour("gutterForeground") is ThemeColour gutter
        ? TerminalEscapes.ColourCode(gutter, settings.TrueColour, 30, "38")
        : DefaultGutterCode;

    // bat chooses a syntax only for colour or --strip-ansi=auto, and only for content it prints.
    private bool NeedsSyntax(ContentType? contentType)
    {
        bool printsContent = contentType != ContentType.Binary || settings.Content.ShowNonprintable || settings.Content.Binary == BinaryBehavior.AsText;
        return printsContent && (settings.Coloured || settings.StripAnsi == StripAnsiMode.Auto);
    }

    // Rust gives no full path for a name that holds a NUL, which --file-name may have; bat then goes by the name as it is.
    private string FullPathForSyntax(string given) => given.Contains('\0') ? given : Path.GetFullPath(given, system.CurrentDirectory());

    private SyntaxDefinition SelectSyntax(BatInput input, byte[] firstLine)
    {
        string? path = input.PathForSyntax is string given ? FullPathForSyntax(given) : null;
        string? firstLineText = firstLine.Length > 0 ? DecoratedBatPrinter.DecodeStrictly(firstLine) : null;
        try
        {
            return new SyntaxSelector(settings.Assets.Catalogue, settings.Mapping).Select(new SyntaxSelectionRequest(settings.Language, settings.FallbackSyntax, path, null, firstLineText))
                ?? settings.Assets.Catalogue.Syntaxes.First(syntax => syntax.Name == PlainTextSyntax);
        }
        catch (SyntaxSelectionException unknown)
        {
            throw new BatErrorException(unknown.Message);
        }
    }
}
