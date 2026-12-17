using System.Security.Cryptography;
using System.Text;

namespace Snip.Miller.Dsl.Functions.HashingFunctions;

/// <summary>
/// Miller's <c>md5</c>, <c>sha1</c>, <c>sha256</c> and <c>sha512</c>, ported from <c>pkg/bifs/hashing.go</c>:
/// the digest of a string's UTF-8 bytes in lowercase hex. Only a string or the empty value hashes; any
/// other value, a number read from data included, is <c>(error)</c>.
/// </summary>
internal static class DigestFunctions
{
    /// <summary>Adds the four digest functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("md5", call => Digest(call, MD5.HashData));
        registry.Register("sha1", call => Digest(call, SHA1.HashData));
        registry.Register("sha256", call => Digest(call, SHA256.HashData));
        registry.Register("sha512", call => Digest(call, SHA512.HashData));
    }

    private static MillerValue Digest(MillerFunctionCall call, Func<byte[], byte[]> hash)
    {
        MillerValue input = call.Arguments[0];
        if (input.Kind is not (MillerValueKind.String or MillerValueKind.Empty))
        {
            return MillerValue.Error;
        }

        return MillerValue.FromString(Convert.ToHexStringLower(hash(Encoding.UTF8.GetBytes(input.OutputText))));
    }
}
