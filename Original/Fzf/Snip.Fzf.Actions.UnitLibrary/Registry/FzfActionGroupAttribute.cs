namespace Snip.Fzf.Actions.Registry;

/// <summary>
/// Names an <see cref="IFzfActionGroup"/> of the assembly it is applied to, so that
/// <see cref="FzfActionRegistry.Discover"/> finds the group by reflection over the assembly's attributes.
/// Apply the generic <see cref="FzfActionGroupAttribute{TGroup}"/>; this base is what discovery reads.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public abstract class FzfActionGroupAttribute : Attribute
{
    /// <summary>A new instance of the group this attribute names.</summary>
    /// <returns>The group.</returns>
    public abstract IFzfActionGroup CreateGroup();
}
