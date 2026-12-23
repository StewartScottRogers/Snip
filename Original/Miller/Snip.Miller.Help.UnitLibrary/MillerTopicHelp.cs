namespace Snip.Miller.Help;

/// <summary>The help topics of mlr 6.24.0 whose text never changes, and the file formats' descriptions.</summary>
public static class MillerTopicHelp
{
    private static readonly Dictionary<string, string> TextsByTopic = new(MillerHelpAsset.Read("Topics"), StringComparer.Ordinal);

    /// <summary>Gets what <c>mlr help file-formats</c> prints, a format at a time: the format's name for <c>-i</c> and its text. <c>csv</c> covers TSV too.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> FileFormats { get; } = MillerHelpAsset.Read("FileFormats");

    /// <summary>Gives the text of a topic that never changes, such as <c>topics</c> or <c>mlrrc</c>.</summary>
    /// <param name="topic">The word after <c>mlr help</c>.</param>
    /// <returns>The text, or <see langword="null"/> when this library holds no such topic.</returns>
    public static string? Text(string topic) => TextsByTopic.GetValueOrDefault(topic);
}
