// Altered C# port of duff 0.5.2 src/dufffile.c (Copyright (c) 2005 Camilla Berglund,
// zlib/libpng licence); not the original software.
using System.Security.Cryptography;

namespace Snip.Duff.Grouping;

/// <summary>Reads a file's sample, digest and bytes through <see cref="IDuffFileContents"/>, as duff's <c>get_file_sample</c>, <c>get_file_digest</c> and <c>compare_file_contents</c> do.</summary>
/// <param name="contents">The seam the files are read through.</param>
/// <param name="algorithm">The digest to compute.</param>
/// <param name="reportFailure">Receives each file whose read fails; the file is then marked invalid.</param>
internal sealed class DuffContentReader(IDuffFileContents contents, DuffDigestAlgorithm algorithm, Action<DuffReadFailure> reportFailure)
{
    /// <summary>The number of leading bytes duff samples (<c>SAMPLE_SIZE</c> in duff.h).</summary>
    public const int SampleSize = 4096;

    private const int BufferSize = 8192;

    /// <summary>Reads the file's first bytes, up to <see cref="SampleSize"/>, unless they are already read.</summary>
    /// <param name="candidate">The file.</param>
    /// <returns><see langword="true"/> when the sample is available; <see langword="false"/> when the read failed.</returns>
    public bool TryReadSample(DuffCandidate candidate)
    {
        if (candidate.Sample is not null)
        {
            return true;
        }

        byte[] sample = new byte[Math.Min(SampleSize, candidate.Entry.Size)];
        try
        {
            using Stream stream = contents.OpenRead(candidate.Entry.Path);
            stream.ReadExactly(sample);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return MarkInvalid(candidate, error);
        }

        candidate.Sample = sample;
        return true;
    }

    /// <summary>Computes the digest of the whole file unless it is already computed; a file no larger than its sample is digested from the sample.</summary>
    /// <param name="candidate">The file.</param>
    /// <returns><see langword="true"/> when the digest is available; <see langword="false"/> when the read failed.</returns>
    public bool TryReadDigest(DuffCandidate candidate)
    {
        if (candidate.Digest is not null)
        {
            return true;
        }

        using IncrementalHash hash = IncrementalHash.CreateHash(ToHashAlgorithmName(algorithm));
        if (candidate.Sample is not null && candidate.Entry.Size <= SampleSize)
        {
            hash.AppendData(candidate.Sample);
        }
        else if (candidate.Entry.Size > 0 && !TryAppendWholeFile(candidate, hash))
        {
            return false;
        }

        candidate.Digest = hash.GetHashAndReset();
        return true;
    }

    /// <summary>Compares two files byte by byte, as duff's <c>-t</c> does.</summary>
    /// <param name="first">The first file.</param>
    /// <param name="second">The second file.</param>
    /// <returns><see langword="true"/> when as many leading bytes match as the first file's size.</returns>
    public bool CompareContents(DuffCandidate first, DuffCandidate second)
    {
        using Stream? firstStream = TryOpen(first);
        if (firstStream is null)
        {
            return false;
        }

        using Stream? secondStream = TryOpen(second);
        if (secondStream is null)
        {
            return false;
        }

        return CountMatchingBytes(firstStream, first, secondStream, second) == first.Entry.Size;
    }

    /// <summary>Maps a duff digest to the BCL's name for it.</summary>
    /// <param name="algorithm">The digest.</param>
    /// <returns>The hash algorithm name.</returns>
    internal static HashAlgorithmName ToHashAlgorithmName(DuffDigestAlgorithm algorithm) => algorithm switch
    {
        DuffDigestAlgorithm.Sha1 => HashAlgorithmName.SHA1,
        DuffDigestAlgorithm.Sha256 => HashAlgorithmName.SHA256,
        DuffDigestAlgorithm.Sha384 => HashAlgorithmName.SHA384,
        DuffDigestAlgorithm.Sha512 => HashAlgorithmName.SHA512,
        _ => throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm, "Not a duff digest."),
    };

    private long CountMatchingBytes(Stream firstStream, DuffCandidate first, Stream secondStream, DuffCandidate second)
    {
        long count = 0;
        while (true)
        {
            int firstByte = ReadByteOrEnd(firstStream, first);
            int secondByte = ReadByteOrEnd(secondStream, second);
            if (firstByte != secondByte || firstByte < 0)
            {
                return count;
            }

            count++;
        }
    }

    private int ReadByteOrEnd(Stream stream, DuffCandidate candidate)
    {
        try
        {
            return stream.ReadByte();
        }
        catch (IOException error)
        {
            MarkInvalid(candidate, error);
            return -1;
        }
    }

    private bool TryAppendWholeFile(DuffCandidate candidate, IncrementalHash hash)
    {
        try
        {
            using Stream stream = contents.OpenRead(candidate.Entry.Path);
            byte[] buffer = new byte[BufferSize];
            int read;
            while ((read = stream.Read(buffer)) > 0)
            {
                hash.AppendData(buffer, 0, read);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return MarkInvalid(candidate, error);
        }

        return true;
    }

    private Stream? TryOpen(DuffCandidate candidate)
    {
        try
        {
            return contents.OpenRead(candidate.Entry.Path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            MarkInvalid(candidate, error);
            return null;
        }
    }

    private bool MarkInvalid(DuffCandidate candidate, Exception error)
    {
        candidate.IsInvalid = true;
        reportFailure(new DuffReadFailure(candidate.Entry.Path, error));
        return false;
    }
}
