using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using ChildProcess = System.Diagnostics.Process;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// Which of a child's streams are the terminal although the finder's own are redirected, as fzf 0.76.0's <c>TtyIn</c> and
/// <c>TtyOut</c> open it. <see cref="ChildProcess"/> can only pass its own streams on or make pipes, so on Unix <c>/bin/sh</c>
/// opens <c>/dev/tty</c> and then becomes the program, and on Windows the finder's own streams are the console while the child starts.
/// </summary>
/// <param name="Input">Standard input.</param>
/// <param name="Output">Standard output.</param>
/// <param name="Error">Standard error.</param>
[ExcludeFromCodeCoverage(Justification = "Opens the real terminal for a real child process.")]
internal sealed record TerminalStreams(bool Input, bool Output, bool Error)
{
    private const int StandardInput = -10;
    private const int StandardOutput = -11;
    private const int StandardError = -12;

    private static readonly Lock StreamsGate = new();

    private bool IsAny => Input || Output || Error;

    /// <summary>The streams a request wants on the terminal; none when there is no terminal.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The streams.</returns>
    public static TerminalStreams Of(FzfProcessRequest request)
    {
        TerminalStreams wanted = new(
            request.StandardInputMode == FzfInputMode.Terminal && Console.IsInputRedirected,
            request.StandardOutput == FzfOutputMode.InheritOrTerminal && Console.IsOutputRedirected,
            request.StandardError == FzfOutputMode.InheritOrTerminal && Console.IsErrorRedirected);
        return wanted.IsAny && HasTerminal() ? wanted : new TerminalStreams(false, false, false);
    }

    /// <summary>On Unix, has <c>/bin/sh</c> start the program with the streams opened.</summary>
    /// <param name="startInfo">The child's start information, changed in place.</param>
    /// <returns>Whether it starts <c>/bin/sh</c> now.</returns>
    public bool RedirectThroughShell(ProcessStartInfo startInfo)
    {
        if (!IsAny)
        {
            return false;
        }

        string redirections = (Input ? " </dev/tty" : string.Empty) + (Output ? " >/dev/tty" : string.Empty) + (Error ? " 2>/dev/tty" : string.Empty);
        startInfo.ArgumentList.Insert(0, startInfo.FileName);
        startInfo.ArgumentList.Insert(0, "exec \"$0\" \"$@\"" + redirections);
        startInfo.ArgumentList.Insert(0, "-c");
        startInfo.FileName = "/bin/sh";
        return true;
    }

    /// <summary>Starts the child; on Windows with the streams set to the console meanwhile.</summary>
    /// <param name="child">The child.</param>
    public void Start(ChildProcess child)
    {
        if (!OperatingSystem.IsWindows() || !IsAny)
        {
            child.Start();
            return;
        }

        lock (StreamsGate)
        {
            using SafeFileHandle input = OpenConsole("CONIN$");
            using SafeFileHandle output = OpenConsole("CONOUT$");
            nint[] before = [GetStdHandle(StandardInput), GetStdHandle(StandardOutput), GetStdHandle(StandardError)];
            try
            {
                Set(Input, StandardInput, input);
                Set(Output, StandardOutput, output);
                Set(Error, StandardError, output);
                child.Start();
            }
            finally
            {
                SetStdHandle(StandardInput, before[0]);
                SetStdHandle(StandardOutput, before[1]);
                SetStdHandle(StandardError, before[2]);
            }
        }
    }

    private static bool HasTerminal()
    {
        if (OperatingSystem.IsWindows())
        {
            using SafeFileHandle console = OpenConsole("CONIN$");
            return !console.IsInvalid;
        }

        try
        {
            using FileStream terminal = new("/dev/tty", FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite, bufferSize: 0);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void Set(bool isWanted, int stream, SafeFileHandle console)
    {
        if (isWanted)
        {
            SetStdHandle(stream, console.DangerousGetHandle());
        }
    }

    private static SafeFileHandle OpenConsole(string name)
    {
        const uint ReadAndWrite = 0xC0000000;
        const uint ShareBoth = 3;
        const uint OpenExisting = 3;
        SecurityAttributes inheritable = new() { Length = Marshal.SizeOf<SecurityAttributes>(), InheritHandle = 1 };
        return CreateFile(name, ReadAndWrite, ShareBoth, ref inheritable, OpenExisting, 0, 0);
    }

    [DllImport("kernel32", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, ref SecurityAttributes security, uint disposition, uint flags, nint template);

    [DllImport("kernel32", ExactSpelling = true)]
    private static extern nint GetStdHandle(int stream);

    [DllImport("kernel32", ExactSpelling = true)]
    private static extern int SetStdHandle(int stream, nint handle);

    [StructLayout(LayoutKind.Sequential)]
    private struct SecurityAttributes
    {
        public int Length;
        public nint SecurityDescriptor;
        public int InheritHandle;
    }
}
