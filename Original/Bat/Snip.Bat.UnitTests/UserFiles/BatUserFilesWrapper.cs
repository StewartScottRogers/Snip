namespace Snip.Bat.UserFiles;

/// <summary>A disk that passes everything on to another, for a test to change one answer.</summary>
/// <param name="files">The other.</param>
internal abstract class BatUserFilesWrapper(IBatUserFiles files) : IBatUserFiles
{
    public virtual bool Exists(string path) => files.Exists(path);

    public bool IsFile(string path) => files.IsFile(path);

    public BatFileContents Read(string path) => files.Read(path);

    public BatDirectoryContents List(string path) => files.List(path);

    public string? CreateDirectory(string path) => files.CreateDirectory(path);

    public string? Write(string path, string text) => files.Write(path, text);

    public string? DeleteFile(string path) => files.DeleteFile(path);

    public virtual bool IsLink(string path) => files.IsLink(path);

    public virtual BatFileContents ReadStart(string path, int most) => files.ReadStart(path, most);

    public BatSourceFiles FindBelow(string directory, string extension, StringComparison comparison, bool inNameOrder) => files.FindBelow(directory, extension, comparison, inNameOrder);

    public string? WriteNew(string path, byte[] contents) => files.WriteNew(path, contents);

    public virtual string? MoveOver(string path, string replaced) => files.MoveOver(path, replaced);
}
