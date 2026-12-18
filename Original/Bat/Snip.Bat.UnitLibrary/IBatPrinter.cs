using Snip.Bat.Paging.Ranges;

namespace Snip.Bat;

/// <summary>bat's <c>Printer</c> trait (src/printer.rs): what the controller asks of a printer for one input.</summary>
internal interface IBatPrinter
{
    /// <summary>Writes what comes before the input's lines.</summary>
    /// <param name="isFirstInput">Whether this is the first input of the run.</param>
    void PrintHeader(bool isFirstInput);

    /// <summary>Writes the line bat draws between two line ranges.</summary>
    void PrintSnip();

    /// <summary>Handles one line, which is written only when it is in range.</summary>
    /// <param name="line">The line, its number and whether it is in range.</param>
    void PrintLine(WalkedLine<byte[]> line);

    /// <summary>Writes what comes after the input's lines.</summary>
    void PrintFooter();
}
