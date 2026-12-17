namespace Snip.Csvkit.Csvgrep;

/// <summary>One open group of a pattern being translated, and the scoped flags to restore when it closes.</summary>
/// <param name="PatternStart">The position of its <c>(</c> in the Python pattern.</param>
/// <param name="OutputStart">The position of its opening in the .NET pattern.</param>
/// <param name="Number">Its group number when it captures.</param>
/// <param name="Verbose">The verbose flag outside it.</param>
/// <param name="Ascii">The ASCII flag outside it.</param>
/// <param name="Conditional">Whether it is a conditional <c>(?(id)yes|no)</c>.</param>
internal sealed record PythonRegexGroupFrame(int PatternStart, int OutputStart, int? Number, bool Verbose, bool Ascii, bool Conditional)
{
    /// <summary>Gets or sets the number of <c>|</c> seen directly inside it.</summary>
    public int Alternations { get; set; }
}
