using System.Text;
using Snip.Bat.Decorations.Changes;
using Snip.Bat.Decorations.Style;
using Snip.Bat.Paging.Content;
using Snip.Bat.Paging.Ranges;
using Snip.Bat.Syntax.Definitions;
using Snip.Bat.Syntax.Selection.Catalogue;
using Snip.Bat.Syntax.Selection.Mapping;
using Snip.Bat.Themes.Selection;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>bat's <c>Controller</c> (src/controller.rs): prints each input in turn through the printer the settings
/// call for, reports an input that fails as <c>[bat error]</c> and goes on with the next.</summary>
/// <param name="settings">The run's settings.</param>
/// <param name="system">The environment.</param>
/// <param name="invocation">The standard streams.</param>
internal sealed class BatController(BatSettings settings, BatSystem system, SnipInvocation invocation)
{
    private const string PlainTextSyntax = "Plain Text";

    private static readonly Lazy<SyntaxCatalogue> EmbeddedCatalogue = new(SyntaxCatalogue.LoadEmbedded);

    private bool standardInputRead;

    /// <summary>Gets bat's syntaxes, loaded once per process.</summary>
    public static SyntaxCatalogue Catalogue => EmbeddedCatalogue.Value;

    /// <summary>Prints the inputs.</summary>
    /// <param name="inputs">The inputs, in order.</param>
    /// <returns><see langword="true"/> when every input printed without an error.</returns>
    public bool Run(IReadOnlyList<BatInput> inputs)
    {
        bool noErrors = true;
        for (int index = 0; index < inputs.Count; index++)
        {
            try
            {
                PrintInput(inputs[index], index == 0);
            }
            catch (BatErrorException error)
            {
                BatErrorException.Write(invocation.Error, error.Message);
                noErrors = false;
            }
        }

        return noErrors;
    }

    private void PrintInput(BatInput input, bool isFirstInput)
    {
        byte[] bytes = Open(input);
        IReadOnlyDictionary<int, LineChange>? changes = ReadChanges(input);
        if (IsSkippedByDiff(changes))
        {
            return;
        }

        ContentType? contentType = ContentInspector.Inspect(bytes);
        IReadOnlyList<byte[]> lines = ContentLines.Split(bytes, contentType);
        IBatPrinter printer = settings.LoopThrough
            ? CreateSimplePrinter(contentType)
            : CreateDecoratedPrinter(input, contentType, lines, changes);
        if (lines.Count > 0 || HasHeader())
        {
            printer.PrintHeader(isFirstInput);
        }

        PrintLines(printer, lines, contentType, changes);
        printer.PrintFooter();
    }

    // --diff skips an input with no changes, standard input included.
    private bool IsSkippedByDiff(IReadOnlyDictionary<int, LineChange>? changes) => settings.DiffContext is not null && changes is not { Count: > 0 };

    private bool HasHeader() => (settings.Components & (StyleComponent.HeaderFilename | StyleComponent.HeaderFilesize)) != StyleComponent.None;

    private byte[] Open(BatInput input)
    {
        if (input.FilePath is null)
        {
            string text = standardInputRead ? string.Empty : invocation.Input.ReadToEnd();
            standardInputRead = true;
            return Encoding.UTF8.GetBytes(text);
        }

        BatFileContents contents = system.Files.Read(input.FilePath);
        return contents.Bytes ?? throw new BatErrorException(contents.Error!);
    }

    private IReadOnlyDictionary<int, LineChange>? ReadChanges(BatInput input)
    {
        bool wanted = settings.DiffContext is not null || (!settings.LoopThrough && settings.Components.HasFlag(StyleComponent.Changes));
        return wanted && input.FilePath is not null
            ? system.ReadLineChanges(Path.GetFullPath(input.FilePath, system.CurrentDirectory()))
            : null;
    }

    private void PrintLines(IBatPrinter printer, IReadOnlyList<byte[]> lines, ContentType? contentType, IReadOnlyDictionary<int, LineChange>? changes)
    {
        LineRanges ranges = settings.DiffContext is int context ? DiffRanges(changes!, context) : settings.Ranges;
        Func<byte[], bool>? takesNoNumber = settings.NumberNonblank
            ? line => LineDecoder.Decode(contentType, 2, line).TrimEnd('\r', '\n').Length == 0
            : null;
        foreach (WalkedLine<byte[]> line in LineRangeWalker.Walk(lines, ranges, settings.Components.HasFlag(StyleComponent.Snip), takesNoNumber))
        {
            if (line.StartsNewRange)
            {
                printer.PrintSnip();
            }

            printer.PrintLine(line);
        }
    }

    // --diff shows each changed line with --diff-context lines around it.
    private static LineRanges DiffRanges(IReadOnlyDictionary<int, LineChange> changes, int context) =>
        LineRanges.Create(changes.Keys.Select(line => new LineRange(
            LineRangeBound.Absolute((ulong)Math.Max(line - context, 0)),
            LineRangeBound.Absolute((ulong)line + (ulong)context))));

    // Undecorated, bat checks the syntax only when -l (or -A) names one.
    private SimpleBatPrinter CreateSimplePrinter(ContentType? contentType)
    {
        if (settings.Language is not null && Catalogue.FindByToken(settings.Language) is null)
        {
            throw new BatErrorException(SyntaxSelectionException.UnknownSyntax(settings.Language).Message);
        }

        return new SimpleBatPrinter(settings, contentType, invocation.Output);
    }

    private DecoratedBatPrinter CreateDecoratedPrinter(BatInput input, ContentType? contentType, IReadOnlyList<byte[]> lines, IReadOnlyDictionary<int, LineChange>? changes)
    {
        if (!EmbeddedThemes.Contains(settings.ThemeName))
        {
            _ = EmbeddedThemes.Resolve(settings.ThemeName, invocation.Error);
        }

        bool stripAnsi = StripAnsiResolver.Resolve(settings.StripAnsi, settings.Content.ShowNonprintable, IsPlainText(input, contentType, lines));
        InputDescription description = input.Describe(input.FilePath is null ? null : system.Files.Size(input.FilePath), DecoratedBatPrinter.KindOf(contentType));
        StylePrinter style = new(DecoratedBatPrinter.StyleSettingsFor(settings), description, LineChangeMarkers.ForColumn(changes), invocation.Output);
        return new DecoratedBatPrinter(settings, contentType, stripAnsi, style, invocation.Output);
    }

    // Without colour bat chooses a syntax only for --strip-ansi=auto, and only for content it prints.
    private bool IsPlainText(BatInput input, ContentType? contentType, IReadOnlyList<byte[]> lines)
    {
        bool printsContent = contentType != ContentType.Binary || settings.Content.ShowNonprintable || settings.Content.Binary == BinaryBehavior.AsText;
        if (!printsContent || settings.StripAnsi != StripAnsiMode.Auto)
        {
            return false;
        }

        SyntaxDefinition? syntax = SelectSyntax(input, lines);
        return syntax is null || syntax.Name == PlainTextSyntax;
    }

    private SyntaxDefinition? SelectSyntax(BatInput input, IReadOnlyList<byte[]> lines)
    {
        string? path = input.PathForSyntax is string given ? Path.GetFullPath(given, system.CurrentDirectory()) : null;
        string? firstLine = lines.Count > 0 ? DecoratedBatPrinter.DecodeStrictly(lines[0]) : null;
        try
        {
            return new SyntaxSelector(Catalogue, settings.Mapping).Select(new SyntaxSelectionRequest(settings.Language, settings.FallbackSyntax, path, null, firstLine));
        }
        catch (SyntaxSelectionException unknown)
        {
            throw new BatErrorException(unknown.Message);
        }
    }
}
