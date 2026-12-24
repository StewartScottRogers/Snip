using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Snip.Bat.Cache;

/// <summary>The cache file's bytes (ADR-0355): a mark, the format's number, the SHA-256 of the rest, then the assets as counted
/// texts. Numbers are 32 bits, little-endian. Reading makes texts and nothing else, and refuses whatever does not fit.</summary>
internal static class CustomAssetsFormat
{
    /// <summary>The most bytes a cache file has.</summary>
    public const int LargestFile = 64 * 1024 * 1024;

    /// <summary>The format this version writes, and the only one it reads.</summary>
    public const int Number = 1;

    private const int HeaderLength = 16 + sizeof(int) + SHA256.HashSizeInBytes;

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Gets the 16 bytes every cache file of Snip's starts with, whatever its format's number.</summary>
    public static ReadOnlySpan<byte> Mark => "snip view cache\n"u8;

    /// <summary>Writes the assets.</summary>
    /// <param name="assets">The assets.</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] Write(CustomAssets assets)
    {
        using MemoryStream file = new();
        file.Write(new byte[HeaderLength]);
        using (BinaryWriter writer = new(file, StrictUtf8, leaveOpen: true))
        {
            writer.Write(assets.Blank ? (byte)1 : (byte)0);
            WriteAll(writer, assets.Themes);
            WriteAll(writer, assets.Syntaxes);
        }

        byte[] bytes = file.ToArray();
        Mark.CopyTo(bytes);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(Mark.Length), Number);
        _ = SHA256.HashData(bytes.AsSpan(HeaderLength), bytes.AsSpan(Mark.Length + sizeof(int)));
        return bytes;
    }

    /// <summary>Whether bytes start as a cache file of Snip's does.</summary>
    /// <param name="bytes">A file's first bytes.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    public static bool IsMarked(ReadOnlySpan<byte> bytes) => bytes.StartsWith(Mark);

    /// <summary>Reads the format's number.</summary>
    /// <param name="bytes">A file's bytes.</param>
    /// <returns>The number, or <see langword="null"/> when this is no cache file of Snip's.</returns>
    public static int? ReadNumber(ReadOnlySpan<byte> bytes) => IsMarked(bytes) && bytes.Length >= HeaderLength
        ? BinaryPrimitives.ReadInt32LittleEndian(bytes[Mark.Length..])
        : null;

    /// <summary>Reads the assets of a file whose number is <see cref="Number"/>.</summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>The assets, or <see langword="null"/> when the file is damaged.</returns>
    public static CustomAssets? Read(ReadOnlySpan<byte> bytes)
    {
        ReadOnlySpan<byte> rest = bytes[HeaderLength..];
        if (!bytes[(Mark.Length + sizeof(int))..HeaderLength].SequenceEqual(SHA256.HashData(rest)))
        {
            return null;
        }

        try
        {
            byte blank = Take(ref rest, 1)[0];
            CustomAssets assets = new(blank == 1, ReadAll(ref rest), ReadAll(ref rest));
            return blank <= 1 && rest.IsEmpty ? assets : null;
        }
        catch (Exception damage) when (damage is InvalidDataException or DecoderFallbackException)
        {
            return null;
        }
    }

    private static void WriteAll(BinaryWriter writer, IReadOnlyList<CustomAsset> assets)
    {
        writer.Write(assets.Count);
        foreach (CustomAsset asset in assets)
        {
            WriteText(writer, asset.Name);
            WriteText(writer, asset.Text);
        }
    }

    private static void WriteText(BinaryWriter writer, string text)
    {
        byte[] bytes = StrictUtf8.GetBytes(text);
        writer.Write(bytes.Length);
        writer.Write(bytes);
    }

    private static List<CustomAsset> ReadAll(ref ReadOnlySpan<byte> rest)
    {
        int count = ReadCount(ref rest, CustomAssets.MostOfAKind);
        List<CustomAsset> assets = [];
        for (int index = 0; index < count; index++)
        {
            CustomAsset asset = new(ReadText(ref rest), ReadText(ref rest));
            if (!CustomAssets.IsPrintable(asset.Name))
            {
                throw new InvalidDataException();
            }

            assets.Add(asset);
        }

        return assets;
    }

    private static string ReadText(ref ReadOnlySpan<byte> rest) => StrictUtf8.GetString(Take(ref rest, ReadCount(ref rest, rest.Length)));

    private static int ReadCount(ref ReadOnlySpan<byte> rest, int most)
    {
        int count = BinaryPrimitives.ReadInt32LittleEndian(Take(ref rest, sizeof(int)));
        return count >= 0 && count <= most ? count : throw new InvalidDataException();
    }

    private static ReadOnlySpan<byte> Take(ref ReadOnlySpan<byte> rest, int length)
    {
        if (length > rest.Length)
        {
            throw new InvalidDataException();
        }

        ReadOnlySpan<byte> taken = rest[..length];
        rest = rest[length..];
        return taken;
    }
}
