using Snip.Decompression;

namespace Snip.Gdu.Scanner.Archives;

/// <summary>
/// gdu's <c>--archive-browsing</c>: puts a directory showing what it holds in the place of every zip, jar and tar file of
/// a scanned tree. Archives are read where they lie, headers only, and an archive that cannot be read stays a file.
/// </summary>
/// <param name="fileSystem">The file system the tree was scanned from.</param>
/// <param name="openArchive">Opens an archive from its absolute path, as a stream that can seek.</param>
/// <param name="archivesAtOnce">How many archives are read at once.</param>
/// <param name="limits">What one archive may ask for.</param>
internal sealed class ArchiveBrowser(IScanFileSystem fileSystem, Func<string, Stream> openArchive, int archivesAtOnce, ArchiveLimits limits)
{
    /// <summary>Browses every archive below a directory. The tree's totals are to be computed afterwards.</summary>
    /// <param name="root">The scanned tree's root; a file given as the root is never browsed, as in gdu.</param>
    /// <param name="stopped">Ends the browsing with what is read by then: every other archive stays a file, as in gdu.</param>
    /// <param name="cancellationToken">Stops the browsing.</param>
    public async Task BrowseAsync(DiskItem root, CancellationToken stopped, CancellationToken cancellationToken)
    {
        List<(DiskDirectory Parent, int Index, DiskFile File, ArchiveKind Kind)> archives = FindArchives(root);
        ParallelOptions parallel = new() { MaxDegreeOfParallelism = archivesAtOnce, CancellationToken = cancellationToken };
        await Parallel.ForEachAsync(
            archives,
            parallel,
            (archive, stop) =>
            {
                if (BrowseUnlessStopped(archive.File, archive.Kind, stopped, stop) is DiskDirectory browsed)
                {
                    archive.Parent.PutInPlace(archive.Index, browsed);
                }

                return ValueTask.CompletedTask;
            }).ConfigureAwait(false);
    }

    /// <summary>Reads one archive.</summary>
    /// <param name="file">The archive as it was scanned.</param>
    /// <param name="kind">How it is read.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The directory that stands for it, or <see langword="null"/> when it cannot be read.</returns>
    internal DiskDirectory? TryBrowse(DiskFile file, ArchiveKind kind, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            ArchiveTree tree = new(file, kind == ArchiveKind.Zip ? DiskItemFlag.Zip : DiskItemFlag.Tar, fileSystem.DirectorySeparator, limits);
            ReadInto(tree, file, kind, cancellationToken);
            return tree.Finish();
        }
        catch (Exception failure) when (failure is UnreadableArchiveException or InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private DiskDirectory? BrowseUnlessStopped(DiskFile file, ArchiveKind kind, CancellationToken stopped, CancellationToken cancellationToken)
    {
        using CancellationTokenSource either = CancellationTokenSource.CreateLinkedTokenSource(stopped, cancellationToken);
        try
        {
            return TryBrowse(file, kind, either.Token);
        }
        catch (OperationCanceledException) when (stopped.IsCancellationRequested)
        {
            return null;
        }
    }

    private static List<(DiskDirectory Parent, int Index, DiskFile File, ArchiveKind Kind)> FindArchives(DiskItem root)
    {
        List<(DiskDirectory, int, DiskFile, ArchiveKind)> archives = [];
        Stack<DiskItem> pending = new([root]);
        while (pending.TryPop(out DiskItem? item))
        {
            if (item is DiskDirectory directory)
            {
                AddArchivesIn(directory, archives);
                foreach (DiskItem child in directory.Children)
                {
                    pending.Push(child);
                }
            }
        }

        return archives;
    }

    private static void AddArchivesIn(DiskDirectory directory, List<(DiskDirectory, int, DiskFile, ArchiveKind)> archives)
    {
        for (int index = 0; index < directory.Children.Count; index++)
        {
            DiskItem child = directory.Children[index];
            ArchiveKind kind = KindOf(child);
            if (kind != ArchiveKind.None)
            {
                archives.Add((directory, index, (DiskFile)child, kind));
            }
        }
    }

    private static ArchiveKind KindOf(DiskItem item) =>
        item is DiskFile file && file.IsRegular ? ArchiveName.KindOf(file.Name) : ArchiveKind.None;

    private void ReadInto(ArchiveTree tree, DiskFile file, ArchiveKind kind, CancellationToken cancellationToken)
    {
        // Off Windows the scan calls a named pipe a regular file of 0 bytes, and opening one would wait for a writer.
        using Stream stream = file.ApparentSize == 0 ? Stream.Null : openArchive(file.FullPath);
        switch (kind)
        {
            case ArchiveKind.Zip:
                AddZipEntries(tree, stream, cancellationToken);
                break;
            case ArchiveKind.Tar:
                AddTarEntries(tree, stream, cancellationToken);
                break;
            default:
                using (Stream decompressed = Decompress(stream, kind))
                {
                    AddTarEntries(tree, decompressed, cancellationToken);
                }

                break;
        }
    }

    private static Stream Decompress(Stream file, ArchiveKind kind) => kind switch
    {
        ArchiveKind.GzipTar => new GzipTarStream(file),
        ArchiveKind.Bzip2Tar => new DecompressedStream(CompressedStreams.DecodeBzip2(file)),
        _ => new DecompressedStream(CompressedStreams.DecodeXz(file)),
    };

    private void AddZipEntries(ArchiveTree tree, Stream stream, CancellationToken cancellationToken)
    {
        foreach (ZipEntry entry in ZipCentralDirectory.ReadEntries(stream))
        {
            cancellationToken.ThrowIfCancellationRequested();
            tree.CountEntry();
            string[] names = ArchiveEntryPath.NamesOf(entry.Path, fileSystem.IsWindows);
            if (entry.IsDirectory)
            {
                tree.EnsureDirectory(names);
            }
            else if (names.Length > 0)
            {
                tree.AddFile(names, entry.Size, entry.CompressedSize, entry.ModificationTime);
            }
        }
    }

    private void AddTarEntries(ArchiveTree tree, Stream stream, CancellationToken cancellationToken)
    {
        TarReader reader = new(stream, cancellationToken);
        while (reader.ReadNext() is TarEntry entry)
        {
            tree.CountEntry();
            string[] names = ArchiveEntryPath.NamesOf(entry.Path, fileSystem.IsWindows);
            if (names.Length > 0)
            {
                AddTarEntry(tree, entry, names);
            }
        }
    }

    // As in gdu, entries of other types are not shown: devices, pipes, and files with holes in GNU tar's old format.
    private static void AddTarEntry(ArchiveTree tree, TarEntry entry, string[] names)
    {
        switch (entry.Type)
        {
            case TarEntryType.Directory:
                tree.EnsureDirectory(names).ModificationTime = entry.ModificationTime;
                break;
            case TarEntryType.RegularFile or TarEntryType.HardLink or TarEntryType.SymbolicLink:
                tree.AddFile(names, entry.Size, entry.Size, entry.ModificationTime);
                break;
        }
    }
}
