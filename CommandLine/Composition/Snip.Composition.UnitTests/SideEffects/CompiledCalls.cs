using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace Snip.Composition.SideEffects;

/// <summary>Reads, from a compiled assembly, every .NET member its code calls, creates or takes a delegate of, and every native function it imports.</summary>
internal static class CompiledCalls
{
    private const int TwoByteOpCodePrefix = 0xFE;

    private static readonly Dictionary<int, OpCode> OpCodesByValue = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null)!)
        .ToDictionary(code => (int)(ushort)code.Value);

    /// <summary>Reads an assembly's calls.</summary>
    /// <param name="path">The assembly.</param>
    /// <returns>Each call once per calling type.</returns>
    public static IReadOnlyCollection<CompiledCall> Read(string path)
    {
        using PEReader file = new(File.OpenRead(path));
        MetadataReader metadata = file.GetMetadataReader();
        HashSet<CompiledCall> calls = [];
        foreach (MethodDefinition method in metadata.MethodDefinitions.Select(metadata.GetMethodDefinition))
        {
            string caller = OutermostTypeName(metadata, method.GetDeclaringType());
            if (method.Attributes.HasFlag(MethodAttributes.PinvokeImpl))
            {
                calls.Add(new CompiledCall(caller, CompiledCall.Native, metadata.GetString(method.GetImport().Name), false));
            }

            if (method.RelativeVirtualAddress != 0)
            {
                calls.UnionWith(ReadBody(metadata, caller, file.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!));
            }
        }

        return calls;
    }

    private static IEnumerable<CompiledCall> ReadBody(MetadataReader metadata, string caller, byte[] code)
    {
        int position = 0;
        while (position < code.Length)
        {
            int value = code[position++];
            if (value == TwoByteOpCodePrefix)
            {
                value = (value << 8) | code[position++];
            }

            OpCode operation = OpCodesByValue[value];
            if (operation.OperandType is OperandType.InlineMethod or OperandType.InlineTok
                && ReadMember(metadata, caller, MetadataTokens.EntityHandle(BitConverter.ToInt32(code, position))) is { } call)
            {
                yield return call;
            }

            position += OperandLength(operation, code, position);
        }
    }

    private static int OperandLength(OpCode operation, byte[] code, int position) => operation.OperandType switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        OperandType.InlineSwitch => 4 + (4 * BitConverter.ToInt32(code, position)),
        _ => 4,
    };

    private static CompiledCall? ReadMember(MetadataReader metadata, string caller, EntityHandle handle)
    {
        if (handle.Kind == HandleKind.MethodSpecification)
        {
            handle = metadata.GetMethodSpecification((MethodSpecificationHandle)handle).Method;
        }

        if (handle.Kind != HandleKind.MemberReference)
        {
            return null;
        }

        MemberReference member = metadata.GetMemberReference((MemberReferenceHandle)handle);
        if (member.GetKind() != MemberReferenceKind.Method || member.Parent.Kind != HandleKind.TypeReference)
        {
            return null;
        }

        TypeReference type = metadata.GetTypeReference((TypeReferenceHandle)member.Parent);
        return new CompiledCall(
            caller,
            $"{metadata.GetString(type.Namespace)}.{metadata.GetString(type.Name)}",
            metadata.GetString(member.Name),
            TakesAStringFirst(metadata.GetBlobReader(member.Signature)));
    }

    // Asked only of constructors, whose return type is always the one byte of void.
    private static bool TakesAStringFirst(BlobReader signature)
    {
        signature.ReadSignatureHeader();
        int parameterCount = signature.ReadCompressedInteger();
        return signature.ReadSignatureTypeCode() == SignatureTypeCode.Void
            && parameterCount > 0
            && signature.ReadSignatureTypeCode() == SignatureTypeCode.String;
    }

    // The code of a lambda, an iterator or an async method is in a nested type.
    private static string OutermostTypeName(MetadataReader metadata, TypeDefinitionHandle handle)
    {
        TypeDefinition type = metadata.GetTypeDefinition(handle);
        TypeDefinitionHandle outer = type.GetDeclaringType();
        return outer.IsNil ? $"{metadata.GetString(type.Namespace)}.{metadata.GetString(type.Name)}" : OutermostTypeName(metadata, outer);
    }
}
