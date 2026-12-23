using System.Buffers.Binary;

namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>Answers extent map requests from a script, one step a request, and records what was asked.</summary>
internal sealed class ScriptedExtentMapCalls(params Func<byte[], int>[] steps) : IExtentMapCalls
{
    private int _asked;

    public int Descriptor { get; init; } = 7;

    public List<string> Log { get; } = [];

    /// <summary>An answer holding these extents.</summary>
    public static Func<byte[], int> Extents(params (ulong Start, ulong Length, uint Flags)[] extents) => request =>
    {
        BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(20), (uint)extents.Length);
        for (int index = 0; index < extents.Length; index++)
        {
            Span<byte> extent = request.AsSpan(32 + (index * 56), 56);
            extent.Fill(0xFF);
            BinaryPrimitives.WriteUInt64LittleEndian(extent, extents[index].Start);
            BinaryPrimitives.WriteUInt64LittleEndian(extent[16..], extents[index].Length);
            BinaryPrimitives.WriteUInt32LittleEndian(extent[40..], extents[index].Flags);
        }

        return 0;
    };

    public static Func<byte[], int> ExtentCount(uint count) => request =>
    {
        BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(20), count);
        return 0;
    };

    public int Open(string path)
    {
        Log.Add("open " + path);
        return Descriptor;
    }

    public int ReadExtents(int descriptor, byte[] request)
    {
        ulong start = BinaryPrimitives.ReadUInt64LittleEndian(request);
        Assert.AreEqual(ulong.MaxValue - start, BinaryPrimitives.ReadUInt64LittleEndian(request.AsSpan(8)));
        Assert.AreEqual(0UL, BinaryPrimitives.ReadUInt64LittleEndian(request.AsSpan(16)), "no flags, nothing mapped yet");
        Assert.AreEqual(256UL, BinaryPrimitives.ReadUInt64LittleEndian(request.AsSpan(24)), "room for 256 extents, nothing reserved");
        Assert.HasCount(32 + (256 * 56), request);
        Log.Add($"ask {descriptor} from {start}");
        return steps[_asked++](request);
    }

    public void Close(int descriptor) => Log.Add("close " + descriptor);
}
