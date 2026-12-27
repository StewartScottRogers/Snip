using System.Text;
using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller;

/// <summary>
/// Where the readers write the comment lines that <c>--pass-comments</c> passes on: the held output, so that a comment comes out after
/// what the verbs and the writer have already written for the records before it, as in mlr 6.24.0, which sends it down the record
/// stream as text. It does not go through the verbs. <see cref="MillerChain.TakesComments"/> says when it is dropped.
/// </summary>
/// <param name="output">The run's output.</param>
/// <param name="chain">The verb chain the records go through.</param>
internal sealed class MillerPassedCommentOutput(MillerOutput output, MillerChain chain) : TextWriter
{
    /// <summary>Gets the style whose control characters as text a comment takes, as the names and values of the records do (ADR-0415).</summary>
    public FieldTextStyle FieldText { get; init; } = FieldTextStyle.Unchanged;

    /// <inheritdoc/>
    public override Encoding Encoding => Encoding.UTF8;

    /// <inheritdoc/>
    public override void Write(char value) => this.Write(value.ToString());

    /// <inheritdoc/>
    public override void Write(string? value)
    {
        if (chain.TakesComments)
        {
            output.WriteStandardOutput(this.FieldText.WithoutControls(value ?? string.Empty));
        }
    }
}
