namespace Snip.Miller.Dsl.Functions;

/// <summary>The status of one path, the fields of the map <c>stat</c> gives.</summary>
/// <param name="Name">The <c>name</c> field: the path's last component.</param>
/// <param name="Size">The <c>size</c> field: the length in bytes.</param>
/// <param name="Mode">The <c>mode</c> field: the permission bits, printed in octal.</param>
/// <param name="ModifiedEpochSeconds">The <c>modtime</c> field: the last write time in epoch seconds.</param>
/// <param name="IsDirectory">The <c>isdir</c> field.</param>
public sealed record MillerFileStatus(string Name, long Size, int Mode, long ModifiedEpochSeconds, bool IsDirectory);
