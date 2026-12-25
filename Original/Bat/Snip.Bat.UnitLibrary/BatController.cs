using System.Text;
using Snip.Bat.Decorations.Changes;
using Snip.Bat.Decorations.Style;
using Snip.Bat.Paging.Content;
using Snip.Bat.Paging.Ranges;
using Snip.Cancellation;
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

    /// <summary>Prints the inputs.</summary>
    /// <param name="inputs">The inputs, in order.</param>
    /// <returns><see langword="true"/> when every input printed without an error.</returns>
    /// <exception cref="BatErrorException">An input failed and the run stops at the first error.</exception>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public bool Run(IReadOnlyList<BatInput> inputs)
    {
        using CancellableCalls calls = new(invocation.Cancellation);
        BufferedContent standardInput = new(new StandardInputBytes(invocation, calls, system.Windows).Read);
        bool noErrors = true;
        for (int index = 0; index < inputs.Count; index++)
        {
            try
            {
                PrintReadableInput(inputs[index], standardInput, index == 0);
            }
            catch (BatErrorException error) when (!stopsAtFirstError)
            {
                BatErrorException.Write(invocation.Error, error.Message);
                noErrors = false;
            }
        }

        return noErrors;
    }

    private void PrintReadableInput(BatInput input, BufferedContent standardInput, bool isFirstInput)
    {
        try
        {
            PrintInput(input, standardInput, isFirstInput);
        }
        catch (InvalidDataException error)
        {
            throw new BatErrorException(error.Message); // A line too long to hold, or a caller's stream that cannot be decoded.
        }
    }

    private void PrintInput(BatInput input, BufferedContent standardInput, bool isFirstInput)
    {
        ContentLines lines = Open(input, standardInput);
        IReadOnlyDictionary<int, LineChange>? changes = ReadChanges(input);
        if (IsSkippedByDiff(changes))
        {
            return;
        }

        IBatPrinter printer = settings.LoopThrough
            ? printers.CreateSimple(lines.ContentType)
            : printers.CreateDecorated(input, lines.ContentType, lines.FirstLine, changes);
        if (lines.FirstLine.Length > 0 || HasHeader())
        {
            printer.PrintHeader(isFirstInput);
        }

        PrintLines(printer, lines, changes);
        printer.PrintFooter();
    }

    // --diff skips an input with no changes, standard input included.
    private bool IsSkippedByDiff(IReadOnlyDictionary<int, LineChange>? changes) => settings.DiffContext is not null && changes is not { Count: > 0 };

    private bool HasHeader() => (settings.Components & (StyleComponent.HeaderFilename | StyleComponent.HeaderFilesize)) != StyleComponent.None;

    // Each - goes on where the one before it stopped, which -r can make before the end.
    private ContentLines Open(BatInput input, BufferedContent standardInput) => input is { Text: null, FilePath: null }
        ? ContentLines.Open(standardInput, settings.Unbuffered)
        : ContentLines.Open(BufferedContent.Of(ReadWhole(input)), givesPieces: false);

    private byte[] ReadWhole(BatInput input)
    {
        if (input.Text is not null)
        {
            return Encoding.UTF8.GetBytes(input.Text);
        }

        BatFileContents contents = system.Files.Read(input.FilePath!);
        return contents.Bytes ?? throw new BatErrorException(contents.Error!);
    }

    private IReadOnlyDictionary<int, LineChange>? ReadChanges(BatInput input)
    {
        bool wanted = settings.DiffContext is not null || (!settings.LoopThrough && settings.Components.HasFlag(StyleComponent.Changes));
        return wanted && input.FilePath is not null
            ? system.ReadLineChanges(Path.GetFullPath(input.FilePath, system.CurrentDirectory()))
            : null;
    }

    private void PrintLines(IBatPrinter printer, ContentLines lines, IReadOnlyDictionary<int, LineChange>? changes)
    {
        LineRanges ranges = settings.DiffContext is int context ? DiffRanges(changes!, context) : settings.Ranges;
        Func<byte[], bool>? takesNoNumber = settings.NumberNonblank
            ? line => LineDecoder.Decode(lines.ContentType, 2, line).TrimEnd('\r', '\n').Length == 0
            : null;
        foreach (WalkedLine<byte[]> line in LineRangeWalker.Walk(lines.Read(), ranges, settings.Components.HasFlag(StyleComponent.Snip), takesNoNumber))
        {
            invocation.Cancellation.ThrowIfCancellationRequested();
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
