namespace Snip.Eza.Git.UnitTests.Objects;

/// <summary>Writes git delta instructions by hand.</summary>
internal static class DeltaBuilder
{
    public static byte[] Build(int sourceSize, int targetSize, params byte[][] instructions) =>
        [.. EncodeSize(sourceSize), .. EncodeSize(targetSize), .. instructions.SelectMany(instruction => instruction)];

    public static byte[] Insert(params byte[] bytes) => [(byte)bytes.Length, .. bytes];

    public static byte[] Copy(int offset, int size)
    {
        int command = 0x80;
        List<byte> arguments = [];
        for (int index = 0; index < 4; index++)
        {
            byte part = (byte)(offset >> (8 * index));
            command |= part != 0 ? 1 << index : 0;
            arguments.AddRange(part != 0 ? [part] : []);
        }

        for (int index = 0; index < 3; index++)
        {
            byte part = (byte)(size >> (8 * index));
            command |= part != 0 ? 1 << (4 + index) : 0;
            arguments.AddRange(part != 0 ? [part] : []);
        }

        return [(byte)command, .. arguments];
    }

    private static byte[] EncodeSize(int size)
    {
        List<byte> bytes = [];
        do
        {
            int part = size & 0x7f;
            size >>= 7;
            bytes.Add((byte)(size > 0 ? part | 0x80 : part));
        }
        while (size > 0);

        return [.. bytes];
    }
}
