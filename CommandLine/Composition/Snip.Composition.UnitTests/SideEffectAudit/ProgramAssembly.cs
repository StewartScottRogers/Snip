using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace Snip.Composition.SideEffectAudit;

/// <summary>One type of the assemblies that are searched.</summary>
/// <param name="Name">Its full name.</param>
/// <param name="Parents">The full names of its base type and interfaces.</param>
/// <param name="IsClass">Whether nothing of it exists before a constructor ran: not a structure or an interface.</param>
internal sealed record ProgramType(string Name, string[] Parents, bool IsClass);

/// <summary>Reads the methods, calls and source lines of one compiled assembly and its portable PDB.</summary>
internal sealed class ProgramAssembly
{
    private readonly string path;
    private readonly PEReader image;
    private readonly MetadataReader reader;
    private readonly Dictionary<int, CalledMethod?> calledByToken = [];

    private ProgramAssembly(string path)
    {
        this.path = path;
        image = new PEReader(ImmutableArray.Create(File.ReadAllBytes(path)));
        reader = image.GetMetadataReader();
    }

    /// <summary>Gets its types.</summary>
    public List<ProgramType> Types { get; } = [];

    /// <summary>Gets its methods.</summary>
    public List<ProgramMethod> Methods { get; } = [];

    /// <summary>Gets each explicit implementation: the interface's method and the key of the one that implements it.</summary>
    public List<(CalledMethod Declared, string Implementation)> ExplicitImplementations { get; } = [];

    /// <summary>Reads an assembly.</summary>
    /// <param name="path">Its file.</param>
    /// <param name="isSearched">Whether a type, given by its full name, is read.</param>
    public static ProgramAssembly Read(string path, Func<string, bool> isSearched)
    {
        ProgramAssembly assembly = new(path);
        foreach (TypeDefinitionHandle handle in assembly.reader.TypeDefinitions)
        {
            string name = TypeNames.Of(assembly.reader, handle);
            if (isSearched(name))
            {
                assembly.ReadType(assembly.reader.GetTypeDefinition(handle), name);
            }
        }

        return assembly;
    }

    /// <summary>Finds the source file, from the repository's root, and line of an instruction.</summary>
    /// <param name="method">The method that holds it.</param>
    /// <param name="offset">Where it starts.</param>
    /// <returns><c>folder/File.cs:line</c>, or the assembly's file name when it has no PDB.</returns>
    public string FindSource(MethodDefinitionHandle method, int offset)
    {
        string symbols = Path.ChangeExtension(path, ".pdb");
        if (!File.Exists(symbols))
        {
            return Path.GetFileName(path);
        }

        using MetadataReaderProvider provider = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(File.ReadAllBytes(symbols)));
        MetadataReader pdb = provider.GetMetadataReader();
        SequencePoint? found = null;
        foreach (SequencePoint point in pdb.GetMethodDebugInformation(method.ToDebugInformationHandle()).GetSequencePoints())
        {
            if (!point.IsHidden && (found is null || point.Offset <= offset))
            {
                found = point;
            }
        }

        return found is SequencePoint line
            ? $"{FromRoot(pdb.GetString(pdb.GetDocument(line.Document).Name))}:{line.StartLine}"
            : Path.GetFileName(path);
    }

    /// <summary>Finds the regions of a method that handle exceptions.</summary>
    /// <param name="method">The method.</param>
    public ImmutableArray<ExceptionRegion> ExceptionRegionsOf(MethodDefinitionHandle method) => BodyOf(reader.GetMethodDefinition(method))!.ExceptionRegions;

    /// <summary>Names the method a call's token stands for.</summary>
    /// <param name="token">The token.</param>
    /// <returns>The method, or null for a type or a field.</returns>
    public CalledMethod? Resolve(int token)
    {
        if (!calledByToken.TryGetValue(token, out CalledMethod? called))
        {
            called = Describe(MetadataTokens.EntityHandle(token));
            calledByToken.Add(token, called);
        }

        return called;
    }

    /// <summary>Names the type a token stands for.</summary>
    /// <param name="token">The token.</param>
    public string NameType(int token) => TypeNames.Of(reader, MetadataTokens.EntityHandle(token));

    /// <summary>Whether a field belongs to a type.</summary>
    /// <param name="type">The type's full name.</param>
    /// <param name="token">The field's token.</param>
    public bool DeclaresField(string type, int token) =>
        TypeNames.Of(reader, reader.GetFieldDefinition((FieldDefinitionHandle)MetadataTokens.EntityHandle(token)).GetDeclaringType()) == type;

    /// <summary>Names a field of this assembly.</summary>
    /// <param name="token">Its token.</param>
    public string NameField(int token) => reader.GetString(reader.GetFieldDefinition((FieldDefinitionHandle)MetadataTokens.EntityHandle(token)).Name);

    /// <summary>Finds the number a compiler-made state machine starts from: an async method's is -1, an iterator's 0 and an async iterator's -3.</summary>
    /// <param name="type">The full name of its type.</param>
    public long FirstStateOf(string type)
    {
        string[] parents = Types.First(known => known.Name == type).Parents;
        return !parents.Contains("System.Runtime.CompilerServices.IAsyncStateMachine") ? 0 : parents.Contains("System.Collections.Generic.IAsyncEnumerator`1") ? -3 : -1;
    }

    /// <summary>Counts what <c>calli</c> takes from the stack and tells whether it gives something back.</summary>
    /// <param name="token">The token of its signature.</param>
    public (int Taken, bool ReturnsValue) DescribeIndirectCall(int token)
    {
        MethodSignature<string> signature = reader.GetStandaloneSignature((StandaloneSignatureHandle)MetadataTokens.EntityHandle(token)).DecodeMethodSignature(TypeNames.Instance, null);
        return (signature.ParameterTypes.Length + (signature.Header.IsInstance ? 1 : 0) + 1, signature.ReturnType != "System.Void");
    }

    // Folders of a build machine differ, and CI maps them to /_/: the path starts at the repository's own top folder.
    private static string FromRoot(string document)
    {
        string source = document.Replace('\\', '/');
        int start = new[] { "/Original/", "/Shared/", "/CommandLine/" }.Max(folder => source.LastIndexOf(folder, StringComparison.Ordinal));
        return source[(start + 1)..];
    }

    private void ReadType(TypeDefinition type, string name)
    {
        string baseType = type.BaseType.IsNil ? string.Empty : TypeNames.Of(reader, type.BaseType);
        IEnumerable<string> interfaces = type.GetInterfaceImplementations().Select(handle => TypeNames.Of(reader, reader.GetInterfaceImplementation(handle).Interface));
        bool isClass = !type.Attributes.HasFlag(TypeAttributes.Interface) && baseType is not ("System.ValueType" or "System.Enum");
        Types.Add(new ProgramType(name, [baseType, .. interfaces], isClass));
        foreach (MethodImplementationHandle handle in type.GetMethodImplementations())
        {
            MethodImplementation implementation = reader.GetMethodImplementation(handle);
            ExplicitImplementations.Add((Describe(implementation.MethodDeclaration)!, Describe(implementation.MethodBody)!.Key));
        }

        foreach (MethodDefinitionHandle handle in type.GetMethods())
        {
            Methods.Add(ReadMethod(handle));
        }
    }

    private ProgramMethod ReadMethod(MethodDefinitionHandle handle)
    {
        MethodDefinition method = reader.GetMethodDefinition(handle);
        List<IlInstruction> instructions = BodyOf(method) is MethodBodyBlock body ? IlInstruction.Decode(body.GetILReader()) : [];
        List<CallSite> sites = [];
        foreach (IlInstruction instruction in instructions)
        {
            if (instruction.Code.Value == OpCodes.Calli.Value)
            {
                sites.Add(new CallSite(instruction.Offset, SideEffectCatalogue.FunctionPointer, IsCall: true, IsConstruction: false));
            }
            else if (instruction.Code.OperandType is OperandType.InlineMethod or OperandType.InlineTok && Resolve((int)instruction.Operand) is CalledMethod called)
            {
                bool isCall = instruction.Code.FlowControl == FlowControl.Call;
                sites.Add(new CallSite(instruction.Offset, called, isCall, instruction.Code.Value == OpCodes.Newobj.Value));
            }
        }

        return new ProgramMethod(this, handle, DescribeDefinition(handle), method.Attributes.HasFlag(MethodAttributes.Static), method.Attributes.HasFlag(MethodAttributes.Virtual))
        {
            Instructions = instructions,
            Sites = sites,
        };
    }

    private MethodBodyBlock? BodyOf(MethodDefinition method) => method.RelativeVirtualAddress == 0 ? null : image.GetMethodBody(method.RelativeVirtualAddress);

    private CalledMethod? Describe(EntityHandle handle)
    {
        switch (handle.Kind)
        {
            case HandleKind.MethodDefinition:
                return DescribeDefinition((MethodDefinitionHandle)handle);
            case HandleKind.MemberReference:
                MemberReference member = reader.GetMemberReference((MemberReferenceHandle)handle);
                if (member.GetKind() != MemberReferenceKind.Method)
                {
                    return null;
                }

                string type = member.Parent.Kind == HandleKind.MethodDefinition ? DescribeDefinition((MethodDefinitionHandle)member.Parent).Type : TypeNames.Of(reader, member.Parent);
                return Make(type, reader.GetString(member.Name), member.DecodeMethodSignature(TypeNames.Instance, null));
            case HandleKind.MethodSpecification:
                MethodSpecification generic = reader.GetMethodSpecification((MethodSpecificationHandle)handle);
                CalledMethod method = Describe(generic.Method)!;
                string? started = method.Name == "Start" ? generic.DecodeSignature(TypeNames.Instance, null).FirstOrDefault(IsStateMachine) : null;
                return started is null ? method : method with { StateMachine = started };
            default:
                return null;
        }
    }

    private CalledMethod DescribeDefinition(MethodDefinitionHandle handle)
    {
        MethodDefinition method = reader.GetMethodDefinition(handle);
        CalledMethod called = Make(TypeNames.Of(reader, method.GetDeclaringType()), reader.GetString(method.Name), method.DecodeSignature(TypeNames.Instance, null));
        bool isNative = method.Attributes.HasFlag(MethodAttributes.PinvokeImpl);
        if (isNative)
        {
            return called with { EntryPoint = reader.GetString(method.GetImport().Name) };
        }

        // A method without a body that is not abstract is filled in by the runtime: UnsafeAccessor reaches any private member.
        bool isAccessor = method.GetCustomAttributes().Any(attribute => Describe(reader.GetCustomAttribute(attribute).Constructor)?.Type == "System.Runtime.CompilerServices.UnsafeAccessorAttribute");
        return isAccessor ? called with { EntryPoint = "UnsafeAccessor" } : called;
    }

    private static CalledMethod Make(string type, string name, MethodSignature<string> signature) => new(
        type,
        name,
        [.. signature.ParameterTypes],
        signature.Header.IsInstance,
        signature.ReturnType,
        name == ".ctor" && IsStateMachine(type) ? type : null);

    private static bool IsStateMachine(string type) => type.Contains(">d", StringComparison.Ordinal) && type[(type.LastIndexOf('/') + 1)..].StartsWith('<');
}
