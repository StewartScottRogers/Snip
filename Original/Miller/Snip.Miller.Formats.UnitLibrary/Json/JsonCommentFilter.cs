using System.Text;
using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Json;

/// <summary>
/// Hands the JSON parser its input with comment lines taken out: a line that starts with the comment prefix is
/// dropped, or written to the comment output ending in a line feed (a carriage return before it dropped) when
/// comments are passed, as mlr 6.24.0 does.
/// </summary>
internal sealed class JsonCommentFilter : TextReader
{
    private readonly TextReader input;
    private readonly string prefix;
    private readonly TextWriter? passTo;
    private string line = string.Empty;
    private int position;

    /// <summary>Initializes a new instance of the <see cref="JsonCommentFilter"/> class.</summary>
    /// <param name="input">The whole input.</param>
    /// <param name="prefix">The prefix that marks a comment line.</param>
    /// <param name="passTo">Where comment lines go, or <see langword="null"/> to drop them.</param>
    public JsonCommentFilter(TextReader input, string prefix, TextWriter? passTo)
    {
        this.input = input;
        this.prefix = prefix;
        this.passTo = passTo;
    }

    /// <summary>Gets the most characters a line may hold.</summary>
    public int LongestText { get; init; } = RecordTextLimit.LongestText;

    /// <inheritdoc/>
    public override int Peek() => this.HasCharacter() ? this.line[this.position] : -1;

    /// <inheritdoc/>
    public override int Read() => this.HasCharacter() ? this.line[this.position++] : -1;

    private bool HasCharacter()
    {
        while (this.position == this.line.Length)
        {
            string? next = this.ReadLineWithFeed();
            if (next is null)
            {
                return false;
            }

            this.position = 0;
            this.line = next.StartsWith(this.prefix, StringComparison.Ordinal) ? this.Comment(next) : next;
        }

        return true;
    }

    private string Comment(string comment)
    {
        this.passTo?.Write(comment.TrimEnd('\n').TrimEnd('\r') + "\n");
        return string.Empty;
    }

    private string? ReadLineWithFeed()
    {
        StringBuilder text = new();
        int character;
        while ((character = this.input.Read()) != -1)
        {
            RecordTextLimit.CheckRoom(text, 1, this.LongestText).Append((char)character);
            if (character == '\n')
            {
                break;
            }
        }

        return text.Length == 0 ? null : text.ToString();
    }
}
