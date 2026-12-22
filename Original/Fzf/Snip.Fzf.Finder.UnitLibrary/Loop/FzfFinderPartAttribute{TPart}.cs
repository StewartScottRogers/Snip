namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// Attaches <typeparamref name="TPart"/> to every finder: <c>[assembly: FzfFinderPart&lt;MyPart&gt;]</c> in the part's own file.
/// No list of parts exists, and no type is found by scanning, so native AOT keeps the constructor.
/// </summary>
/// <typeparam name="TPart">The part.</typeparam>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
internal sealed class FzfFinderPartAttribute<TPart> : FzfFinderPartAttribute
    where TPart : FzfFinderPart, new()
{
    /// <inheritdoc/>
    public override FzfFinderPart CreatePart() => new TPart();
}
