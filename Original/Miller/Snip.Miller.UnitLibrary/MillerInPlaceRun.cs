using System.IO.Compression;
using System.Text;
using Snip.Miller.Options;

namespace Snip.Miller;

/// <summary>
/// <c>-I</c>: replaces each file with the output of a run of its own, as mlr 6.24.0's <c>processFilesInPlace</c> does. The output goes to a
/// new file beside the original, which takes the original's place only when the whole run succeeded, so a run that fails in any way leaves
/// the original as it was. The first file that fails ends the run; the files before it stay rewritten (ADR-0329).
/// A run that is cancelled leaves the original as it was too (ADR-0381).
/// </summary>
/// <param name="files">The files.</param>
/// <param name="reader">The options the files are read with.</param>
/// <param name="standardError">Standard error.</param>
/// <param name="makeRun">Makes the run for one file.</param>
/// <param name="cancellation">Stops the runs.</param>
internal sealed class MillerInPlaceRun(IMillerFiles files, MillerReaderOptions reader, TextWriter standardError, Func<MillerRewrittenFile, MillerRun> makeRun, CancellationToken cancellation)
{
    private const int WriterBufferSize = 64 * 1024;

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    private static readonly string[] UrlSchemes = ["http://", "https://", "file://"];

    /// <summary>Rewrites the files in order.</summary>
    /// <param name="fileNames">Their names on the command line.</param>
    /// <returns>The exit code: of the first file that failed, else 0.</returns>
    public int Run(IEnumerable<string> fileNames) => fileNames.Select(this.Rewrite).FirstOrDefault(exitCode => exitCode != 0);

    private int Rewrite(string fileName)
    {
        try
        {
            if (UrlSchemes.Any(scheme => fileName.StartsWith(scheme, StringComparison.Ordinal)))
            {
                // As mlr: a file that is not there is that first, whatever its name looks like. Windows cannot tell, as no file can have such a name.
                files.ThrowIfNotFound(fileName);
                throw new IOException("http://, https://, and file:// URLs are not updateable in place");
            }

            using IMillerReplacementFile replacement = files.CreateReplacement(fileName);
            return this.RunInto(replacement, fileName);
        }
        catch (IOException exception)
        {
            standardError.Write($"mlr: {exception.Message}\n");
            return 1;
        }
    }

    private int RunInto(IMillerReplacementFile replacement, string fileName)
    {
        // Closed only after a run that succeeded: closing it writes what it still holds, which is not wanted after a failure.
        Stream? compressor = this.Compressor(replacement.Content, fileName);
        StreamWriter output = new(compressor ?? replacement.Content, Utf8, WriterBufferSize, leaveOpen: true);
        MillerRun run = makeRun(new MillerRewrittenFile(fileName, output));
        int exitCode = run.Run();
        if (run.HasStreamedEverything)
        {
            output.Dispose();
            compressor?.Dispose();

            // A command the run used may have been stopped, and then the run has succeeded with a part of what it should have written.
            cancellation.ThrowIfCancellationRequested();
            replacement.ReplaceOriginal();
        }

        return exitCode;
    }

    /// <summary>Gives the stream that compresses the output as the input is compressed, or <see langword="null"/> when it is not.</summary>
    private Stream? Compressor(Stream content, string fileName)
    {
        if (MillerPrepipe.IsAskedForBy(reader))
        {
            throw new IOException("input with --prepipe or --prepipex is not updateable in place");
        }

        return MillerInputOpener.EncodingOf(fileName, reader) switch
        {
            MillerFileInputEncoding.Bzip2 => throw new IOException("bzip2 is not currently supported for in-place mode"),
            MillerFileInputEncoding.Zstd => throw new IOException("zstd is not currently supported for in-place mode"),
            MillerFileInputEncoding.Gzip => new GZipStream(content, CompressionLevel.Optimal, leaveOpen: true),
            MillerFileInputEncoding.Zlib => new ZLibStream(content, CompressionLevel.Optimal, leaveOpen: true),
            _ => null,
        };
    }
}
