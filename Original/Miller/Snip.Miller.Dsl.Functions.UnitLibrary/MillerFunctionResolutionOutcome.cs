namespace Snip.Miller.Dsl.Functions;

/// <summary>What looking a function call up in the registry found.</summary>
public enum MillerFunctionResolutionOutcome
{
    /// <summary>The name is Miller's, the argument count fits and snip implements it.</summary>
    Resolved,

    /// <summary>Miller has no built-in function by that name, or the registry holds no implementation of it; Miller exits 1.</summary>
    UnknownName,

    /// <summary>The name is Miller's but the argument count does not fit; Miller exits 1.</summary>
    WrongArgumentCount,
}
