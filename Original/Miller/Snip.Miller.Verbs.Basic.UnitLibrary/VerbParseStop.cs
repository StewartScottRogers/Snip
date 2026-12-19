namespace Snip.Miller.Verbs.Basic;

/// <summary>Ends a verb's flag parsing early with the answer it gives: its help or its error.</summary>
/// <param name="answer">The answer.</param>
internal sealed class VerbParseStop(VerbParse answer) : Exception(answer.ErrorText)
{
    /// <summary>Gets the answer the verb gives.</summary>
    public VerbParse Answer { get; } = answer;
}
