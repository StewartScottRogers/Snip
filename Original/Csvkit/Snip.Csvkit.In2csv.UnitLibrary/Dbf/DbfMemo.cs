namespace Snip.Csvkit.In2csv.Dbf;

/// <summary>One memo read from a memo file: its bytes, and whether Visual FoxPro marks it binary (<c>BinaryMemo</c>), so it is not decoded.</summary>
/// <param name="Bytes">The memo's bytes.</param>
/// <param name="IsBinary">Whether it is a picture, an object or of an unknown type.</param>
internal sealed record DbfMemo(byte[] Bytes, bool IsBinary);
