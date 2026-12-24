using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;

namespace Snip.Composition.SideEffectAudit;

/// <summary>One decoded instruction of a method body.</summary>
/// <param name="Offset">Where it starts.</param>
/// <param name="Next">Where the next one starts.</param>
/// <param name="Code">The operation.</param>
/// <param name="Operand">Its number, token, variable index or branch target, else 0.</param>
/// <param name="Targets">Where a switch goes, else empty.</param>
internal sealed record IlInstruction(int Offset, int Next, OpCode Code, long Operand, int[] Targets)
{
    private static readonly Dictionary<ushort, OpCode> Codes = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null)!)
        .ToDictionary(code => (ushort)code.Value);

    /// <summary>Decodes a method body.</summary>
    /// <param name="il">Its bytes.</param>
    public static List<IlInstruction> Decode(BlobReader il)
    {
        List<IlInstruction> instructions = [];
        while (il.RemainingBytes > 0)
        {
            int offset = il.Offset;
            ushort value = il.ReadByte();
            if (value == 0xFE)
            {
                value = (ushort)(0xFE00 | il.ReadByte());
            }

            OpCode code = Codes[value];
            int[] targets = [];
            long operand = 0;
            if (code.OperandType == OperandType.InlineSwitch)
            {
                int[] distances = new int[il.ReadInt32()];
                for (int index = 0; index < distances.Length; index++)
                {
                    distances[index] = il.ReadInt32();
                }

                targets = [.. distances.Select(distance => il.Offset + distance)];
            }
            else
            {
                operand = ReadOperand(ref il, code.OperandType);
            }

            instructions.Add(new IlInstruction(offset, il.Offset, code, operand, targets));
        }

        return instructions;
    }

    private static long ReadOperand(ref BlobReader il, OperandType type)
    {
        switch (type)
        {
            case OperandType.InlineNone:
                return 0;
            case OperandType.ShortInlineBrTarget:
                int near = il.ReadSByte();
                return il.Offset + near;
            case OperandType.InlineBrTarget:
                int far = il.ReadInt32();
                return il.Offset + far;
            case OperandType.ShortInlineI:
                return il.ReadSByte();
            case OperandType.ShortInlineVar:
                return il.ReadByte();
            case OperandType.InlineVar:
                return il.ReadUInt16();
            case OperandType.InlineI8:
                return il.ReadInt64();
            case OperandType.InlineR:
                _ = il.ReadDouble();
                return 0;
            case OperandType.ShortInlineR:
                _ = il.ReadSingle();
                return 0;
            default:
                return il.ReadInt32(); // a number or a token
        }
    }
}
