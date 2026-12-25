using System.Text;

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Miller's <c>bytes</c>, ported from <c>pkg/bifs/types.go</c>: a string or empty becomes its UTF-8
/// bytes, bytes, absent and JSON null come back unchanged, and anything else is an error.
/// </summary>
internal static class BytesFunction
{
    /// <summary>Adds <c>bytes</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry) =>
        registry.Register("bytes", call => ToBytes(call.Arguments[0]));

    private static MillerValue ToBytes(MillerValue input) => input.Kind switch
    {
        MillerValueKind.String or MillerValueKind.Empty => MillerValue.FromBytes(MillerTextEncoding.Instance.GetBytes(input.OutputText)),
        MillerValueKind.Bytes or MillerValueKind.Absent or MillerValueKind.Null => input,
        _ => MillerError.UnacceptableTypes("bytes", input),
    };
}
