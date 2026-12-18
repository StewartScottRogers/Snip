namespace Snip.Miller.Verbs.Basic;

/// <summary>The basic verbs this library ports from mlr 6.24.0, for the command to enumerate.</summary>
public static class BasicVerbs
{
    /// <summary>Gets every basic verb, in Miller's <c>mlr -l</c> order.</summary>
    public static IReadOnlyList<BasicVerb> All { get; } =
    [
        CatVerb.Verb,
        CutVerb.Verb,
        HavingFieldsVerb.Verb,
        HeadVerb.Verb,
        LabelVerb.Verb,
        RenameVerb.Verb,
        ReorderVerb.Verb,
        SortVerb.Verb,
        TailVerb.Verb,
        UniqVerb.Verb,
    ];

    /// <summary>Finds a basic verb by its name.</summary>
    /// <param name="name">The verb's name.</param>
    /// <returns>The verb, or <see langword="null"/> when no basic verb has that name.</returns>
    public static BasicVerb? Find(string name) => All.FirstOrDefault(verb => verb.Name == name);
}
