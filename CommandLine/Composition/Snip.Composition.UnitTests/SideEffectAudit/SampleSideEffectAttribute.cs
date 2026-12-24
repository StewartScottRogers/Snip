namespace Snip.Composition.SideEffectAudit;

/// <summary>Says that <see cref="UngatedSideEffectFinder"/> must report a call in the sample it stands on.</summary>
/// <param name="call">The call as the report names it.</param>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
internal sealed class SampleSideEffectAttribute(string call) : Attribute
{
    public string Call => call;
}
