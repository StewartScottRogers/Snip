using System.Globalization;
using System.Text;
using Snip.SideEffects;

namespace Snip.Fzf.Process.Templates;

/// <summary>
/// Writes the <c>f</c> flag's files as fzf's <c>WriteTemporaryFile</c> does: a new file named
/// <c>fzf-temp-</c> and a random number in the temporary directory, holding UTF-8 text.
/// </summary>
public sealed class SystemTemporaryFileStore : IFzfTemporaryFileStore
{
    private const int Attempts = 10000;

    private readonly string directory;

    private readonly Func<uint> nextNumber;

    /// <summary>Initializes a new instance of the <see cref="SystemTemporaryFileStore"/> class that writes to the system's temporary directory.</summary>
    public SystemTemporaryFileStore()
        : this(Path.GetTempPath())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SystemTemporaryFileStore"/> class that writes to <paramref name="directory"/>.</summary>
    /// <param name="directory">The directory the files go in.</param>
    public SystemTemporaryFileStore(string directory)
        : this(directory, () => (uint)Random.Shared.NextInt64(0, (long)uint.MaxValue + 1))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SystemTemporaryFileStore"/> class with the source of the random part of each name.</summary>
    /// <param name="directory">The directory the files go in.</param>
    /// <param name="nextNumber">Gives the number after <c>fzf-temp-</c>.</param>
    internal SystemTemporaryFileStore(string directory, Func<uint> nextNumber)
    {
        ArgumentNullException.ThrowIfNull(directory);
        this.directory = directory;
        this.nextNumber = nextNumber;
    }

    /// <inheritdoc/>
    public string Create(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (SideEffectGate.FindFileWriteRefusal(Path.Combine(this.directory, "fzf-temp-*")) is not null)
        {
            return string.Empty;
        }

        byte[] bytes = Encoding.UTF8.GetBytes(content);
        for (int attempt = 0; attempt < Attempts; attempt++)
        {
            string path = Path.Combine(this.directory, "fzf-temp-" + this.nextNumber().ToString(CultureInfo.InvariantCulture));
            CreateResult result = TryCreate(path, bytes);
            if (result != CreateResult.NameTaken)
            {
                return result == CreateResult.Created ? path : string.Empty;
            }
        }

        return string.Empty;
    }

    /// <inheritdoc/>
    public void Delete(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // fzf's removeFiles ignores every failure.
        }
    }

    private static CreateResult TryCreate(string path, byte[] bytes)
    {
        try
        {
            using FileStream stream = new(path, FileMode.CreateNew, FileAccess.Write);
            stream.Write(bytes);
            return CreateResult.Created;
        }
        catch (IOException) when (File.Exists(path))
        {
            return CreateResult.NameTaken;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return CreateResult.Failed;
        }
    }

    private enum CreateResult
    {
        Created,
        NameTaken,
        Failed,
    }
}
