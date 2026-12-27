using System.Text;
using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller;

/// <summary>
/// Writes Miller's messages to a terminal with the control characters of the names, arguments and data they quote as text, so that none of
/// them can drive the terminal (ADR-0415). Tab, line feed and the carriage return just before a line feed stay. mlr sends them all as they are.
/// Each message comes in one write. What the user's own program writes, as <c>eprint</c> does, does not go through here.
/// </summary>
/// <param name="terminal">The terminal.</param>
internal sealed class MillerMessageWriter(TextWriter terminal) : TextWriter
{
    private static readonly FieldTextStyle ControlsAsText = new() { ControlCharactersAsText = true };

    /// <inheritdoc/>
    public override Encoding Encoding => terminal.Encoding;

    /// <inheritdoc/>
    public override void Flush() => terminal.Flush();

    /// <inheritdoc/>
    public override void Write(char value) => this.Write(value.ToString());

    /// <inheritdoc/>
    public override void Write(char[] buffer, int index, int count) => this.Write(new string(buffer, index, count));

    /// <inheritdoc/>
    public override void Write(string? value) => terminal.Write(AsText(value ?? string.Empty));

    /// <summary>Gives a message with its control characters as text, a carriage return too unless it ends a line with the line feed after it.</summary>
    private static string AsText(string message) =>
        string.Join("\r\n", ControlsAsText.WithoutControls(message).Split("\r\n").Select(part => part.Replace("\r", "^M", StringComparison.Ordinal)));
}
