using System.Diagnostics.CodeAnalysis;
using Snip.SideEffects;

namespace Snip.Fzf;

/// <summary>
/// The files of one popup, all in one directory only this user can open: the script, which holds the environment, what the
/// finder writes, what <c>become</c> hands back and the pipe of standard input. Disposing removes each of them and then the
/// directory.
/// </summary>
internal sealed class FzfPopupFiles : IDisposable
{
    private readonly string directory;
    private readonly List<string> made = [];
    private bool isRemoved;

    private FzfPopupFiles(string directory)
    {
        this.directory = directory;
        Output = Path.Combine(directory, "output");
        Script = Path.Combine(directory, "script");
        Become = FzfPopupBecome.FileFor(Script);
    }

    /// <summary>Gets where the finder in the popup writes its standard output.</summary>
    public string Output { get; }

    /// <summary>Gets the script the popup runs.</summary>
    public string Script { get; }

    /// <summary>Gets where the finder in the popup writes <c>become</c>'s command.</summary>
    public string Become { get; }

    /// <summary>Creates the empty files of a popup in a directory, readable and writable by this user alone.</summary>
    /// <param name="directory">An empty directory of this user's own.</param>
    /// <returns>The files.</returns>
    public static FzfPopupFiles Create(string directory)
    {
        FzfPopupFiles files = new(directory);
        try
        {
            files.CreateEmpty(files.Output);
            files.CreateEmpty(files.Script);
            files.CreateEmpty(files.Become);
            return files;
        }
        catch
        {
            files.Dispose();
            throw;
        }
    }

    /// <summary>Gives the path of a pipe the caller makes in the directory, which is removed with the rest.</summary>
    /// <param name="name">The pipe's name.</param>
    /// <returns>The path.</returns>
    public string NameOfPipe(string name)
    {
        string path = Path.Combine(directory, name);
        made.Add(path);
        return path;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (isRemoved)
        {
            return;
        }

        isRemoved = true;
        foreach (string path in made)
        {
            File.Delete(path);
        }

        Directory.Delete(directory);
    }

    private void CreateEmpty(string path)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        using FileStream stream = new(path, OptionsForThisUserAlone());
        made.Add(path);
    }

    // Whatever the umask is.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static FileStreamOptions OptionsForThisUserAlone()
    {
        FileStreamOptions options = new() { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        return options;
    }
}
