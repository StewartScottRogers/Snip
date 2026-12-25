using System.Text;
using Snip.Bat.Decorations.Changes;
using Snip.Bat.Decorations.Style;
using Snip.Bat.Paging.Content;
using Snip.Bat.Paging.Ranges;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>bat's <c>Controller</c> (src/controller.rs): prints each input in turn through the printer the settings
/// call for, reports an input that fails as <c>[bat error]</c> and goes on with the next.</summary>
/// <param name="settings">The run's settings.</param>
/// <param name="system">The environment.</param>
/// <param name="invocation">The standard streams.</param>
/// <param name="stopsAtFirstError">Whether an input that fails ends the run with its error rather than being reported here.</param>
internal sealed class BatController(BatSettings settings, BatSystem system, SnipInvocation invocation, bool stopsAtFirstError = false)
{
    private readonly BatPrinterFactory printers = new(settings, system, invocation.Output, invocation.Error);

    private bool standardInputRead;

    /// <summary>Prints the inputs.</summary>
    /// <param name="inputs">The inputs, in order.</param>
    /// <returns><see langword="true"/> when every input printed without an error.</returns>
    /// <exception cref="BatErrorException">An input failed and the run stops at the first error.</exception>
    public bool Run(IReadOnlyList<BatInput> inputs)
    {
        bool noErrors = true;
        for (int index = 0; index < inputs.Count; index++)
        {
            try
            {
                PrintInput(inputs[index], index == 0);
            }
            catch (BatErrorException error) when (!stopsAtFirstError)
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
            ? printers.CreateSimple(contentType)
            : printers.CreateDecorated(input, contentType, lines, changes);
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
        if (input.Text is not null)
        {
            return Encoding.UTF8.GetBytes(input.Text);
        }

        if (input.FilePath is null)
        {
            byte[] standardInput = standardInputRead ? [] : StandardStreamBytes.ReadToEnd(invocation.Input);
            standardInputRead = true;
            return standardInput;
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
}
