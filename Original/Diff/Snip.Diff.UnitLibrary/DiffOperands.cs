using System.Text;
using Snip.Cancellation;

namespace Snip.Diff;

/// <summary>
/// Turns the two operands into two opened inputs: <c>-</c> is standard input, and a directory beside a file stands for the file of
/// the same name inside it. Comparing two directories is not yet ported.
/// </summary>
internal sealed class DiffOperands(IDiffFileSystem fileSystem, DiffNames names, TimeProvider clock, CancellableCalls calls, TextReader input) : IDisposable
{
    private const string StandardInput = "-";
    private const string NoSuchFile = "No such file or directory";

    private static readonly (Type Kind, string Words)[] Reasons =
    [
        (typeof(FileNotFoundException), NoSuchFile),
        (typeof(DirectoryNotFoundException), NoSuchFile),
        (typeof(ArgumentException), NoSuchFile),
        (typeof(NotSupportedException), NoSuchFile),
        (typeof(UnauthorizedAccessException), "Permission denied"),
        (typeof(PathTooLongException), "File name too long"),
        (typeof(IOException), "Input/output error"),
    ];

    private readonly List<Stream> opened = [];

    /// <summary>Tells whether both operands name the same existing thing by the same words, which diff does not read.</summary>
    /// <param name="old">The first operand.</param>
    /// <param name="new">The second operand.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    public bool AreOneFile(string old, string @new) =>
        old == @new && (old == StandardInput || fileSystem.Exists(old));

    /// <summary>Opens both operands, reporting each that cannot be opened.</summary>
    /// <param name="old">The first operand.</param>
    /// <param name="new">The second operand.</param>
    /// <param name="windows">Whether names are divided by <c>\</c> too, and <c>/dev/null</c> is to be provided.</param>
    /// <returns>The two inputs.</returns>
    /// <exception cref="DiffTroubleException">An operand cannot be opened or compared.</exception>
    public (DiffInput Old, DiffInput New) Open(string old, string @new, bool windows)
    {
        (old, @new) = FilesMeant(old, @new, windows);
        StringBuilder failures = new();
        DiffInput? first = TryOpen(old, windows, failures);
        DiffInput? second = TryOpen(@new, windows, failures);
        return failures.Length == 0 ? (first!, second!) : throw new DiffTroubleException(failures.ToString());
    }

    // A directory beside a file means the file of the same name in it.
    private (string Old, string New) FilesMeant(string old, string @new, bool windows)
    {
        bool oldIsDirectory = fileSystem.IsDirectory(old);
        if (oldIsDirectory == fileSystem.IsDirectory(@new))
        {
            return oldIsDirectory
                ? throw new DiffTroubleException("snip diff: comparing two directories is not yet ported from GNU diff.\n")
                : (old, @new);
        }

        string file = oldIsDirectory ? @new : old;
        RefuseMissing(file, windows);
        string inside = Inside(oldIsDirectory ? old : @new, file, windows);
        return oldIsDirectory ? (inside, @new) : (old, inside);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (Stream stream in opened)
        {
            stream.Dispose();
        }
    }

    // Beside a directory, a file that is not there is reported by its own name, not looked for inside the directory.
    private void RefuseMissing(string file, bool windows)
    {
        StringBuilder failures = new();
        if (file != StandardInput && !fileSystem.Exists(file) && TryOpen(file, windows, failures) is null)
        {
            throw new DiffTroubleException(failures.ToString());
        }
    }

    // The path of the file in the directory that has the other operand's name.
    private string Inside(string directory, string file, bool windows)
    {
        if (file == StandardInput)
        {
            throw new DiffTroubleException("diff: cannot compare '-' to a directory\n");
        }

        char[] separators = windows ? ['/', '\\'] : ['/'];
        string name = file[(file.LastIndexOfAny(separators) + 1)..];
        return $"{directory.TrimEnd(separators)}/{name}";
    }

    private DiffInput? TryOpen(string path, bool windows, StringBuilder failures)
    {
        if (path == StandardInput)
        {
            return new DiffInput(path, StandardInputBytes(), Now());
        }

        // The pinned Windows build has /dev/null, and Git Bash turns it into nul for a program such as snip.
        if (windows && (path == "/dev/null" || path.Equals("nul", StringComparison.OrdinalIgnoreCase)))
        {
            return new DiffInput(path, Stream.Null, Now());
        }

        try
        {
            (Stream content, DateTime modified) = fileSystem.Open(path);
            Stream owned = calls.Own(content);
            opened.Add(owned);
            return new DiffInput(path, owned, modified);
        }
        catch (Exception exception) when (ReasonFor(exception) is { } reason)
        {
            string line = $"diff: {names.InMessage(path)}: {reason}\n";

            // Two operands that fail alike by the same name are reported once, as diff does.
            if (failures.ToString() != line)
            {
                failures.Append(line);
            }

            return null;
        }
    }

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;

    // The host's own standard input as bytes; a caller's reader gives text.
    private Stream StandardInputBytes()
    {
        TextReader watched = calls.Watch(input);
        return watched is StreamReader reader ? reader.BaseStream : new MemoryStream(Encoding.UTF8.GetBytes(watched.ReadToEnd()));
    }

    // strerror's words for why a file cannot be read, never .NET's message. The first kind that fits is the one.
    private static string? ReasonFor(Exception exception) =>
        Array.Find(Reasons, reason => reason.Kind.IsInstanceOfType(exception)).Words;
}
