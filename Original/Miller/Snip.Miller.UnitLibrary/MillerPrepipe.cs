using Snip.Miller.Dsl.Parser;
using Snip.Miller.Options;
using Snip.SideEffects;

namespace Snip.Miller;

/// <summary>
/// Reads inputs through the command of <c>--prepipe</c> or <c>--prepipex</c>, as mlr 6.24.0's <c>openPrepipedHandleForRead</c> does.
/// <c>--prepipe</c> gives the command the file as its standard input, so the file's name reaches no shell. <c>--prepipex</c> puts
/// the name on the command line, quoted so that the shell takes nothing in it for its own (ADR-0321).
/// </summary>
/// <param name="processes">Starts the commands.</param>
/// <param name="standardInput">The run's standard input.</param>
internal sealed class MillerPrepipe(IMillerProcesses processes, TextReader standardInput) : IDisposable
{
    /// <summary>What <c>cmd.exe</c> may act on even between double quotes, or outside them, in the order of mlr's message.</summary>
    private const string CmdSpecialCharacters = "%!&|<>^\"";

    private readonly List<Stream> outputs = [];

    /// <summary>Tells whether inputs are read through a command. An empty one is none, as in mlr.</summary>
    /// <param name="reader">The options an input is read with.</param>
    /// <returns>Whether they are.</returns>
    public static bool IsAskedForBy(MillerReaderOptions reader) => !string.IsNullOrEmpty(reader.Prepipe);

    /// <summary>Starts the command for one input.</summary>
    /// <param name="fileName">The input's name, taken as it is written; empty for standard input.</param>
    /// <param name="reader">The options it is read with, which name a command.</param>
    /// <returns>What the command writes.</returns>
    /// <exception cref="IOException">The command was not started; the message is Go's.</exception>
    public Stream Start(string fileName, MillerReaderOptions reader)
    {
        bool namesFile = reader.PrepipeIsRaw && fileName.Length > 0;
        string command = namesFile ? $"{reader.Prepipe} {QuoteFileName(fileName, processes.ShellIsCmd)}" : reader.Prepipe!;
        string? inputFile = namesFile || fileName.Length == 0 ? null : fileName;
        SideEffectGate.ThrowIfProgramRefused(command);
        Stream output = processes.StartReading(command, inputFile, standardInput);
        this.outputs.Add(output);
        return output;
    }

    /// <summary>Stops every command whose output was not read to its end.</summary>
    public void Dispose() => this.outputs.ForEach(output => output.Dispose());

    /// <summary>Quotes a file's name for the shell's command line, as mlr's <c>escapeFileNameForPopen</c> does.</summary>
    /// <param name="fileName">The name.</param>
    /// <param name="shellIsCmd">Whether the shell is <c>cmd.exe</c>.</param>
    /// <returns>One word of the command line, which no command takes for an option.</returns>
    /// <exception cref="IOException">The name holds a character <c>cmd.exe</c> could act on.</exception>
    internal static string QuoteFileName(string fileName, bool shellIsCmd)
    {
        if (!shellIsCmd)
        {
            return "'" + PutInDirectoryIfDashed(fileName, "./").Replace("'", @"'\''", StringComparison.Ordinal) + "'";
        }

        return fileName.AsSpan().IndexOfAny(CmdSpecialCharacters) < 0
            ? "\"" + PutInDirectoryIfDashed(fileName, @".\") + "\""
            : throw new IOException(
                $"filename {GoStringQuoting.Quote(fileName)} contains one of the characters {CmdSpecialCharacters}, which can't be passed safely to cmd.exe with --prepipex");
    }

    private static string PutInDirectoryIfDashed(string fileName, string directory) => fileName.StartsWith('-') ? directory + fileName : fileName;
}
