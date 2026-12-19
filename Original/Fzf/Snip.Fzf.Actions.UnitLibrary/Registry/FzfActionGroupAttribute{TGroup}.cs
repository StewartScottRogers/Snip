namespace Snip.Fzf.Actions.Registry;

/// <summary>
/// Names the action group <typeparamref name="TGroup"/>: a group's own file carries
/// <c>[assembly: FzfActionGroup&lt;TheGroup&gt;]</c>. The group is created with <c>new()</c>, not
/// <see cref="Activator"/>, so discovery stays safe under trimming and native ahead-of-time compilation.
/// </summary>
/// <typeparam name="TGroup">The group.</typeparam>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class FzfActionGroupAttribute<TGroup> : FzfActionGroupAttribute
    where TGroup : IFzfActionGroup, new()
{
    /// <inheritdoc/>
    public override IFzfActionGroup CreateGroup() => new TGroup();
}
