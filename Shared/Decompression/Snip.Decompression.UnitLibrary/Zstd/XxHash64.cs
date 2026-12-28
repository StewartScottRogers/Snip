using System.Buffers.Binary;
using System.Numerics;

namespace Snip.Decompression.Zstd;

/// <summary>XXH64 with seed 0 over bytes given in pieces, whose low 32 bits are a frame's checksum.</summary>
internal sealed class XxHash64
{
    private const ulong Prime1 = 0x9E3779B185EBCA87;
    private const ulong Prime2 = 0xC2B2AE3D27D4EB4F;
    private const ulong Prime3 = 0x165667B19E3779F9;
    private const ulong Prime4 = 0x85EBCA77C2B2AE63;
    private const ulong Prime5 = 0x27D4EB2F165667C5;
    private const int StripeSize = 32;

    private readonly ulong[] lanes = [unchecked(Prime1 + Prime2), Prime2, 0, unchecked(0 - Prime1)];
    private readonly byte[] stripe = new byte[StripeSize];
    private int held;
    private ulong length;

    /// <summary>Adds bytes.</summary>
    /// <param name="bytes">The bytes.</param>
    internal void Append(ReadOnlySpan<byte> bytes)
    {
        length += (ulong)bytes.Length;
        while (!bytes.IsEmpty)
        {
            int count = Math.Min(StripeSize - held, bytes.Length);
            bytes[..count].CopyTo(stripe.AsSpan(held));
            held += count;
            bytes = bytes[count..];
            if (held == StripeSize)
            {
                MixStripe();
            }
        }
    }

    /// <summary>The hash of everything added.</summary>
    internal ulong Digest()
    {
        ulong hash = length >= StripeSize ? Merge() : Prime5;
        hash += length;
        ReadOnlySpan<byte> rest = stripe.AsSpan(0, held);
        for (; rest.Length >= 8; rest = rest[8..])
        {
            hash = (BitOperations.RotateLeft(hash ^ Round(0, BinaryPrimitives.ReadUInt64LittleEndian(rest)), 27) * Prime1) + Prime4;
        }

        if (rest.Length >= 4)
        {
            hash = (BitOperations.RotateLeft(hash ^ (BinaryPrimitives.ReadUInt32LittleEndian(rest) * Prime1), 23) * Prime2) + Prime3;
            rest = rest[4..];
        }

        foreach (byte value in rest)
        {
            hash = BitOperations.RotateLeft(hash ^ (value * Prime5), 11) * Prime1;
        }

        return Avalanche(hash);
    }

    private static ulong Round(ulong lane, ulong input) => BitOperations.RotateLeft(lane + (input * Prime2), 31) * Prime1;

    private static ulong Avalanche(ulong hash)
    {
        hash = (hash ^ (hash >> 33)) * Prime2;
        hash = (hash ^ (hash >> 29)) * Prime3;
        return hash ^ (hash >> 32);
    }

    private void MixStripe()
    {
        for (int index = 0; index < lanes.Length; index++)
        {
            lanes[index] = Round(lanes[index], BinaryPrimitives.ReadUInt64LittleEndian(stripe.AsSpan(index * 8)));
        }

        held = 0;
    }

    private ulong Merge()
    {
        ulong hash = BitOperations.RotateLeft(lanes[0], 1) + BitOperations.RotateLeft(lanes[1], 7)
            + BitOperations.RotateLeft(lanes[2], 12) + BitOperations.RotateLeft(lanes[3], 18);
        foreach (ulong lane in lanes)
        {
            hash = ((hash ^ Round(0, lane)) * Prime1) + Prime4;
        }

        return hash;
    }
}
