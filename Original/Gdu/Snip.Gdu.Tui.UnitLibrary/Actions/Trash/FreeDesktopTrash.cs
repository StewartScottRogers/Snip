using System.Globalization;
using System.Text;
using Snip.SideEffects;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>
/// The user's FreeDesktop trash, as gdu's <c>MoveItemToTrash</c>: <c>$XDG_DATA_HOME/Trash</c>, else
/// <c>~/.local/share/Trash</c>, with the item in <c>files/</c> and where it was in <c>info/</c>.
/// </summary>
/// <param name="files">The disk.</param>
/// <param name="readVariable">Reads an environment variable.</param>
/// <param name="clock">Tells the time of deletion.</param>
internal sealed class FreeDesktopTrash(ITrashFiles files, Func<string, string?> readVariable, TimeProvider clock) : ITrash
{
    private const int NoEntry = 2;
    private const int Exists = 17;
    private const int OtherDevice = 18;
    private const int LastAttempt = 10_000;
    private const int OwnerOnly = 448; // 0o700

    /// <inheritdoc/>
    public TrashResult Move(string path, string name)
    {
        if (SideEffectGate.FindFileWriteRefusal(path) is string refusal)
        {
            return TrashResult.Failed(refusal);
        }

        if (TrashRoot() is not string root)
        {
            return TrashResult.Failed("$HOME is not defined");
        }

        string held = $"{root}/files";
        string info = $"{root}/info";
        string? failure = MakeDirectories(held) ?? MakeDirectories(info);
        return failure is null ? MoveInto(held, info, path, name) : TrashResult.Failed(failure);
    }

    private string? TrashRoot()
    {
        if (readVariable("XDG_DATA_HOME") is { Length: > 0 } data)
        {
            return $"{data.TrimEnd('/')}/Trash";
        }

        return readVariable("HOME") is { Length: > 0 } home ? $"{home.TrimEnd('/')}/.local/share/Trash" : null;
    }

    // As Go's MkdirAll, one level at a time, so that each is the user's alone.
    private string? MakeDirectories(string path)
    {
        Stack<string> missing = new();
        string? failure = FindMissing(path, missing);
        while (failure is null && missing.TryPop(out string? next))
        {
            failure = MakeDirectory(next);
        }

        return failure;
    }

    // Fills missing with path and what is above it up to the first directory that is there, the highest on top.
    private string? FindMissing(string path, Stack<string> missing)
    {
        string current = path;
        while (current.Length > 0)
        {
            if (files.FindDirectory(current, out bool isDirectory) == 0)
            {
                if (!isDirectory)
                {
                    return $"mkdir {current}: {files.Reason(20)}";
                }

                break;
            }

            missing.Push(current);
            current = current[..Math.Max(current.LastIndexOf('/'), 0)];
        }

        return null;
    }

    // One that appeared meanwhile is as good as one made.
    private string? MakeDirectory(string path)
    {
        int error = files.MakeDirectory(path, OwnerOnly);
        return error == 0 || (files.FindDirectory(path, out bool isDirectory) == 0 && isDirectory) ? null : $"mkdir {path}: {files.Reason(error)}";
    }

    private TrashResult MoveInto(string held, string info, string path, string name)
    {
        for (int attempt = 0; attempt <= LastAttempt; attempt++)
        {
            (string? candidate, string? refused) = Reserve(held, info, path, name);
            if (candidate is null)
            {
                return TrashResult.Failed(refused!);
            }

            (string? failure, bool isTaken) = MovePath(path, $"{held}/{candidate}");
            if (failure is null)
            {
                return new TrashResult(true, null);
            }

            _ = files.Remove($"{info}/{candidate}.trashinfo", isDirectory: false);
            if (!isTaken)
            {
                return TrashResult.Failed(failure);
            }
        }

        return NoUniqueName(name);
    }

    private static TrashResult NoUniqueName(string name) => TrashResult.Failed($"could not find unique trash name for {name}");

    // The .trashinfo file, made only when it is not there, reserves the name for this item.
    private (string? Name, string? Failure) Reserve(string held, string info, string path, string name)
    {
        for (int attempt = 0; attempt <= LastAttempt; attempt++)
        {
            string candidate = attempt == 0 ? name : string.Create(CultureInfo.InvariantCulture, $"{name}.{attempt + 1}");
            (bool isFree, string? failure) = TryReserve($"{held}/{candidate}", $"{info}/{candidate}.trashinfo", path);
            if (failure is not null)
            {
                return (null, failure);
            }

            if (isFree)
            {
                return (candidate, null);
            }
        }

        return (null, NoUniqueName(name).Failure);
    }

    private (bool IsFree, string? Failure) TryReserve(string destination, string infoFile, string path)
    {
        (bool IsFree, string? Failure) before = LookForFree(destination);
        if (!before.IsFree)
        {
            return before;
        }

        int error = files.CreateFile(infoFile, InfoOf(path));
        if (error != 0)
        {
            return (false, error == Exists ? null : $"open {infoFile}: {files.Reason(error)}");
        }

        // A file without a .trashinfo may be there all the same, and is not overwritten.
        (bool IsFree, string? Failure) after = LookForFree(destination);
        if (!after.IsFree)
        {
            _ = files.Remove(infoFile, isDirectory: false);
        }

        return after;
    }

    private (bool IsFree, string? Failure) LookForFree(string destination)
    {
        int error = files.Look(destination, out _);
        return (error == NoEntry, error is 0 or NoEntry ? null : $"lstat {destination}: {files.Reason(error)}");
    }

    private (string? Failure, bool IsTaken) MovePath(string from, string to)
    {
        int error = files.Rename(from, to);
        return error switch
        {
            0 => (null, false),
            OtherDevice => new CrossDeviceMove(files).Move(from, to),
            _ => ($"rename {from} {to}: {files.Reason(error)}", error == Exists),
        };
    }

    private byte[] InfoOf(string path)
    {
        StringBuilder escaped = new();
        foreach (byte value in PathBytes.Of(path))
        {
            if (char.IsAsciiLetterOrDigit((char)value) || "/-._~".Contains((char)value, StringComparison.Ordinal))
            {
                escaped.Append((char)value);
            }
            else
            {
                escaped.Append(CultureInfo.InvariantCulture, $"%{value:X2}");
            }
        }

        string date = clock.GetLocalNow().ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
        return Encoding.UTF8.GetBytes($"[Trash Info]\nPath={escaped}\nDeletionDate={date}\n");
    }
}
