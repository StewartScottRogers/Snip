using System.Reflection;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Names a part of the finder an assembly holds; use <see cref="FzfFinderPartAttribute{TPart}"/>.</summary>
internal abstract class FzfFinderPartAttribute : Attribute
{
    /// <summary>Creates the part.</summary>
    /// <returns>A new part.</returns>
    public abstract FzfFinderPart CreatePart();

    /// <summary>Creates every part <paramref name="assembly"/> names, for one run of the finder.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The parts.</returns>
    public static IReadOnlyList<FzfFinderPart> CreateParts(Assembly assembly) =>
        [.. assembly.GetCustomAttributes<FzfFinderPartAttribute>().Select(attribute => attribute.CreatePart())];
}
