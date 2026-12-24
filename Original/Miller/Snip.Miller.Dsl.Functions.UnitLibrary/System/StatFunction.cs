namespace Snip.Miller.Dsl.Functions.SystemFunctions;

/// <summary>
/// Miller's <c>stat</c>, ported from <c>pkg/bifs/system.go</c>: a map of <c>name</c>, <c>size</c>,
/// <c>mode</c>, <c>modtime</c> and <c>isdir</c>. <c>mode</c> is Go's file mode, the permission bits
/// with bit 31 set for a directory, an int that prints in octal with a leading zero (<c>0666</c>,
/// <c>020000000777</c>). A value that is not a string or empty, or a path that cannot be read, gives
/// <c>(error)</c>.
/// </summary>
internal static class StatFunction
{
    private const uint DirectoryModeBit = 1u << 31;

    /// <summary>Adds <c>stat</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry) => registry.Register("stat", Stat);

    private static MillerValue Stat(MillerFunctionCall call)
    {
        MillerValue path = call.Arguments[0];
        if (path.Kind is not (MillerValueKind.String or MillerValueKind.Empty))
        {
            return MillerError.NeededType("system", path, "string");
        }

        MillerFileStatus? status = call.Context.FileStatusReader.ReadStatus(path.OutputText);
        return status is null ? MillerValue.Error : MillerValue.FromMap(ToMap(status));
    }

    private static MillerMap ToMap(MillerFileStatus status)
    {
        uint mode = unchecked((uint)status.Mode) | (status.IsDirectory ? DirectoryModeBit : 0u);
        MillerMap map = new();
        map.Put("name", MillerValue.FromString(status.Name));
        map.Put("size", MillerValue.FromInt(status.Size));
        map.Put("mode", MillerValue.InferFromText("0" + Convert.ToString((long)mode, 8), leadingZeroIsOctal: true));
        map.Put("modtime", MillerValue.FromInt(status.ModifiedEpochSeconds));
        map.Put("isdir", MillerValue.FromBoolean(status.IsDirectory));
        return map;
    }
}
