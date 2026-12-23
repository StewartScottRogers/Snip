namespace Snip.Miller.Help;

/// <summary>One section of <c>mlr help flags</c> in mlr 6.24.0, such as the comments-in-data flags.</summary>
/// <param name="Heading">The section's name in capitals, such as <c>COMMENTS-IN-DATA FLAGS</c>.</param>
/// <param name="Introduction">What mlr prints between the heading and the first flag; its lines all end in a line feed.</param>
/// <param name="Flags">Each flag the section describes: its name, and its names, argument and wrapped description as mlr prints them.</param>
public sealed record MillerFlagHelpSection(string Heading, string Introduction, IReadOnlyList<KeyValuePair<string, string>> Flags)
{
    /// <summary>Gets the word after <c>mlr help</c> that prints this section alone, such as <c>comments-in-data-flags</c>.</summary>
    public string Topic { get; } = Heading.ToLowerInvariant().Replace(' ', '-');
}
