namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>The argument checks Miller's <c>logifit</c> and <c>urand*</c> functions make.</summary>
internal static class MathArguments
{
    /// <summary>Miller's <c>!IsLegit()</c> check, in argument order: the first absent, error or JSON null argument.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>That argument, or <see langword="null"/> when every argument is legit.</returns>
    public static MillerValue? FirstNotLegit(IReadOnlyList<MillerValue> arguments) => arguments.FirstOrDefault(IsNotLegit);

    /// <summary>Tells whether every argument is an int or a float.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns><see langword="true"/> when every argument is a number.</returns>
    public static bool AllNumeric(IReadOnlyList<MillerValue> arguments) => arguments.All(IsNumeric);

    /// <summary>Tells whether every argument is an int.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns><see langword="true"/> when every argument is an int.</returns>
    public static bool AllInts(IReadOnlyList<MillerValue> arguments) => arguments.All(IsInt);

    private static bool IsNotLegit(MillerValue argument) => argument.Kind is MillerValueKind.Absent or MillerValueKind.Error or MillerValueKind.Null;

    private static bool IsNumeric(MillerValue argument) => argument.IsNumeric;

    private static bool IsInt(MillerValue argument) => argument.Kind == MillerValueKind.Int;
}
