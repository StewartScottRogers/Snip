namespace Snip.Miller.Verbs.Reshape;

/// <summary>Every verb this library ports, for the wiring to find by name.</summary>
public static class ReshapeVerbCatalogue
{
    /// <summary>Gets the verbs, one entry each.</summary>
    public static IReadOnlyList<ReshapeVerbEntry> Verbs { get; } =
    [
        FillDownVerb.Entry,
        FillEmptyVerb.Entry,
        NestVerb.Entry,
        ReshapeVerb.Entry,
        Sec2GmtVerb.Entry,
        UnsparsifyVerb.Entry,
    ];

    /// <summary>Finds a verb by its name.</summary>
    /// <param name="name">The verb's name, such as <c>nest</c>.</param>
    /// <returns>The verb, or <see langword="null"/> when this library does not port it.</returns>
    public static ReshapeVerbEntry? Find(string name) => Verbs.FirstOrDefault(verb => verb.Name == name);
}
