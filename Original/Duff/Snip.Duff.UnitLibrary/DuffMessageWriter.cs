// Altered C# port of duff 0.5.2 src/duffutil.c warning and error
// (Copyright (c) 2005 Camilla Berglund, zlib/libpng licence); not the original software.
using Snip.Duff.Verification;

namespace Snip.Duff;

/// <summary>
/// Writes duff's warnings and errors to standard error. duff writes the names and arguments they quote as they are; at a terminal
/// their control characters are written as text (ADR-0415).
/// </summary>
/// <param name="error">Standard error.</param>
/// <param name="errorIsTerminal">Whether standard error is a terminal, whatever standard output is.</param>
internal sealed class DuffMessageWriter(TextWriter error, bool errorIsTerminal)
{
    /// <summary>Writes one line: <c>duff: </c>, the message and a newline.</summary>
    /// <param name="message">The message.</param>
    public void Warn(string message) => error.Write($"duff: {(errorIsTerminal ? ControlCharacterText.Format(message) : message)}\n");
}
