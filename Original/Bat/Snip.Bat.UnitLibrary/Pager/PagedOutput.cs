using Snip.Bat.Pager.Builtin;
using Snip.Command.Abstractions;
using Snip.SideEffects;

namespace Snip.Bat.Pager;

/// <summary>Sends what bat prints to the pager the options and environment choose, or to standard output when nothing
/// is paged, translated from <c>OutputType</c> (src/output.rs).</summary>
/// <param name="system">The environment.</param>
/// <param name="invocation">The standard streams.</param>
internal sealed class PagedOutput(BatSystem system, SnipInvocation invocation)
{
    /// <summary>Prints through the pager.</summary>
    /// <param name="paging">What the options say about paging.</param>
    /// <param name="coloured">Whether it is printed in colour, on which a Windows console must act before the pager starts (ADR-0450).</param>
    /// <param name="print">Prints to the streams given and returns the exit code; the flag says whether to stop at the first
    /// input that fails rather than report it and go on, as bat does under its builtin pager.</param>
    /// <returns>The exit code: that of <paramref name="print"/>, or 0 when the pager quit before everything was printed.</returns>
    /// <exception cref="BatErrorException">The pager's command cannot be split into words, or the pager is bat.</exception>
    /// <exception cref="SideEffectRefusedException">The builtin pager is asked for where the terminal is refused.</exception>
    public int Print(BatPaging paging, bool coloured, Func<SnipInvocation, bool, int> print)
    {
        BatPager? pager = IsUnpaged(paging.Mode) ? null : BatPager.Choose(paging.PagerOption, system.ReadVariable, system.Windows);
        return pager?.Kind switch
        {
            null => print(invocation, false),
            BatPagerKind.Bat => throw new BatErrorException("Use of bat as a pager is disallowed in order to avoid infinite recursion problems"),
            BatPagerKind.Builtin => PrintToBuiltinPager(print),
            _ => PrintToProgram(pager, paging, coloured, print),
        };
    }

    // The help, and at a terminal everything else (ADR-0319), is paged without being asked to, so where no program may run it is printed instead; --paging=always is refused (ADR-0213).
    private static bool IsUnpaged(BatPagingMode mode) =>
        mode == BatPagingMode.Never || (mode == BatPagingMode.QuitIfOneScreen && SideEffectGate.IsRefusing);

    // Without a terminal bat's builtin pager shows nothing and reports nothing (measured); only input errors are seen. At one,
    // leaving it ends bat with 0.
    private int PrintToBuiltinPager(Func<SnipInvocation, bool, int> print) =>
        system.Pagers.IsTerminal(invocation.Output) && ShowInBuiltinPager(print) ? 0 : print(invocation with { Output = TextWriter.Null }, true);

    private bool ShowInBuiltinPager(Func<SnipInvocation, bool, int> print)
    {
        BuiltinPager pager = new(system.Terminal, string.Concat(Path.GetFileName(Environment.ProcessPath)), invocation.Cancellation);
        return pager.TryShow(output => _ = print(invocation with { Output = output }, true));
    }

    private int PrintToProgram(BatPager pager, BatPaging paging, bool coloured, Func<SnipInvocation, bool, int> print)
    {
        using IPagerProcess? process = Start(pager, paging, coloured);
        if (process is null)
        {
            BatErrorException.WriteWarning(invocation.Error, $"Pager '{pager.Program}' not found, outputting to stdout instead");
            return print(invocation, false);
        }

        try
        {
            int exitCode = print(invocation with { Output = process.Input }, false);
            process.Input.Flush();
            return exitCode;
        }
        catch (IOException)
        {
            return 0; // The pager quit first, which bat takes as the end of the run.
        }
    }

    private IPagerProcess? Start(BatPager pager, BatPaging paging, bool coloured)
    {
        string? path = PagerProgramSearch.Find(pager.Program, system.ReadVariable("PATH"), system.Windows, system.Pagers.IsProgram);
        if (path is null)
        {
            return null;
        }

        if (coloured)
        {
            system.Terminal.EnableEscapes(invocation.Output);
        }

        return system.Pagers.Start(PagerCommandLine.Build(pager, path, paging, system.Windows, found => system.Pagers.AskVersion(pager.Program, found)), invocation.Output, invocation.Error, invocation.Cancellation);
    }
}
