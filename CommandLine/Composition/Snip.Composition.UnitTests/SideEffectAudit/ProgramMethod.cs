using System.Reflection.Metadata;

namespace Snip.Composition.SideEffectAudit;

/// <summary>Where a method names another one.</summary>
/// <param name="Offset">The instruction.</param>
/// <param name="Method">The method named.</param>
/// <param name="IsCall">Whether it is called there; else a delegate or a handle is made of it, so its arguments are not known.</param>
/// <param name="IsConstruction">Whether an object is made there.</param>
internal sealed record CallSite(int Offset, CalledMethod Method, bool IsCall, bool IsConstruction);

/// <summary>One method of the assemblies that are searched.</summary>
/// <param name="Assembly">The assembly that holds it.</param>
/// <param name="Handle">Its row there.</param>
/// <param name="Called">Its name and signature.</param>
/// <param name="IsStatic">Whether it needs no object.</param>
/// <param name="IsVirtual">Whether it can implement or override another one.</param>
internal sealed record ProgramMethod(ProgramAssembly Assembly, MethodDefinitionHandle Handle, CalledMethod Called, bool IsStatic, bool IsVirtual)
{
    /// <summary>Gets the instructions, empty without a body.</summary>
    public IReadOnlyList<IlInstruction> Instructions { get; init; } = [];

    /// <summary>Gets the places that name a method, in order.</summary>
    public IReadOnlyList<CallSite> Sites { get; init; } = [];

    /// <summary>Gets the method as it is written in the source: a lambda, local function or state machine is its method's.</summary>
    public string SourceName => SourceNames.Of(Called.Type, Called.Name);
}
