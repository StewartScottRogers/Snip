namespace Snip.Composition.SideEffects;

/// <summary>One member that a type's compiled code uses.</summary>
/// <param name="Caller">The full name of the outermost type the code is in.</param>
/// <param name="Type">The full name of the member's type, or <see cref="Native"/>.</param>
/// <param name="Member">The member's name, <c>.ctor</c> for a constructor, or a native function's.</param>
/// <param name="TakesAStringFirst">Whether it returns nothing and its first parameter is a string, as a constructor that opens a path.</param>
internal sealed record CompiledCall(string Caller, string Type, string Member, bool TakesAStringFirst)
{
    /// <summary>The <see cref="Type"/> of a function imported from a native library.</summary>
    public const string Native = "native";

    /// <summary>Gets the caller and what it uses, as the exceptions name them.</summary>
    public string Route => $"{Caller} -> {Type}.{Member}";
}
