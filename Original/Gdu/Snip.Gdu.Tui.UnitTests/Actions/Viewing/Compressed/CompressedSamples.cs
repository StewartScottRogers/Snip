using System.IO.Compression;
using System.Text;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>Small compressed files. The bzip2 ones were made with bzip2 1.0.8 and the xz ones with xz 5.8.</summary>
internal static class CompressedSamples
{
    /// <summary>The lines hello and world.</summary>
    public static byte[] Bzip2 => Convert.FromBase64String("QlpoOTFBWSZTWWtfsd0AAAJBgAAQBkSQgCAAMQwIIaNpCAcjroeLuSKcKEg1r9jugA==");

    /// <summary>The lines one and two.</summary>
    public static byte[] Xz => Convert.FromBase64String("/Td6WFoAAAFpIt42A8AMCCEBDAAAAAAAftNv6AEAB29uZQp0d28KAOYLuhIAASAIuxnZu5BCmQ0BAAAAAAFZWg==");

    /// <summary>The same lines in two blocks whose headers do not give their sizes.</summary>
    public static byte[] XzOfTwoBlocks => Convert.FromBase64String("/Td6WFoAAAFpIt42AgAhARYAAAB0L+WjAQADb25lCgCfqBf4AgAhARYAAAB0L+WjAQADdHdvCgB0CBeWAAIYBBgEAADaPxx6PjANiwIAAAAAAVla");

    /// <summary>The line three.</summary>
    public static byte[] OtherXz => Convert.FromBase64String("/Td6WFoAAAFpIt42A8AKBiEBDAAAAAAAq3izLQEABXRocmVlCgAAANjFRv8AAR4GwS+kHZBCmQ0BAAAAAAFZWg==");

    /// <summary>A line whose file asks for a dictionary of 128 MiB.</summary>
    public static byte[] XzWithLargeDictionary => Convert.FromBase64String("/Td6WFoAAAFpIt42BMAIBCEBHgAAAAAAAAAAALgBazQBAANvbmUKAJ+oF/gAASAEkFVvspBCmQ0BAAAAAAFZWg==");

    /// <summary>A line behind the delta filter, which the shared decoder does not know.</summary>
    public static byte[] XzWithDeltaFilter => Convert.FromBase64String("/Td6WFoAAAFpIt42BMEIBAMBACEBCAAAAAAAAHX2MioBAANv//elAJ+oF/gAASAEkFVvspBCmQ0BAAAAAAFZWg==");

    public static byte[] Gzip(string text) => Gzip(Encoding.UTF8.GetBytes(text));

    public static byte[] Gzip(byte[] text)
    {
        using MemoryStream compressed = new();
        using (GZipStream gzip = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(text);
        }

        return compressed.ToArray();
    }

    /// <summary>What a file decompresses to and, when it is damaged, a line with the reason after it.</summary>
    public static string ReadAll(byte[] file)
    {
        StringBuilder read = new();
        try
        {
            using Stream text = ViewedText.Of(new MemoryStream(file));
            byte[] buffer = new byte[100];
            for (int count = text.Read(buffer); count > 0; count = text.Read(buffer))
            {
                read.Append(Encoding.UTF8.GetString(buffer, 0, count));
            }
        }
        catch (ViewedFileException failure)
        {
            read.Append("! ").Append(failure.Message);
        }

        return read.ToString();
    }
}
