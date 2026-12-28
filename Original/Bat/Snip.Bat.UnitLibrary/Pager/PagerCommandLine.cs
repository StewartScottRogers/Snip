namespace Snip.Bat.Pager;

/// <summary>The program and arguments bat starts a pager with, translated from <c>OutputType::try_pager</c> (src/output.rs).</summary>
/// <param name="ProgramName">The program as given.</param>
/// <param name="ProgramPath">The program's path.</param>
/// <param name="Arguments">Its arguments.</param>
/// <param name="SetsLessCharset">Whether <c>LESSCHARSET=UTF-8</c> is added to its environment, as it is for less.</param>
internal sealed record PagerCommandLine(string ProgramName, string ProgramPath, IReadOnlyList<string> Arguments, bool SetsLessCharset)
{
    // The first versions of less whose -F needs no --no-init.
    private const int FirstVersionWithoutNoInit = 530;
    private const int FirstWindowsVersionWithoutNoInit = 558;

    /// <summary>Builds the command line. less gets bat's own arguments when none are given or when it comes from <c>PAGER</c>.</summary>
    /// <param name="pager">The pager.</param>
    /// <param name="programPath">Its program's path.</param>
    /// <param name="paging">What the options say about paging.</param>
    /// <param name="windows">Whether this is Windows.</param>
    /// <param name="askVersion">Runs the program at a path with <c>--version</c>; called only when bat's own arguments are used.</param>
    /// <returns>The command line.</returns>
    public static PagerCommandLine Build(BatPager pager, string programPath, BatPaging paging, bool windows, Func<string, PagerVersionAnswer?> askVersion)
    {
        bool isLess = pager.Kind == BatPagerKind.Less;
        bool usesBatsArguments = isLess && (pager.Arguments.Count == 0 || pager.IsFromPagerVariable);
        IReadOnlyList<string> arguments = usesBatsArguments
            ? [.. LessArguments(paging, LessVersion.Read(askVersion(programPath)), windows)]
            : pager.Arguments;
        return new PagerCommandLine(pager.Program, programPath, arguments, isLess);
    }

    private static IEnumerable<string> LessArguments(BatPaging paging, LessVersion version, bool windows)
    {
        bool quitsIfOneScreen = paging.Mode == BatPagingMode.QuitIfOneScreen;
        (bool IsGiven, string Argument)[] arguments =
        [
            (true, "-R"),
            (quitsIfOneScreen, "-F"),
            (paging.ChopsLongLines, "-S"),
            (!version.IsBusyBox, "-K"),
            (quitsIfOneScreen && NeedsNoInit(version, windows), "--no-init"),
        ];
        return arguments.Where(argument => argument.IsGiven).Select(argument => argument.Argument);
    }

    private static bool NeedsNoInit(LessVersion version, bool windows) =>
        !version.IsBusyBox && (version.Number ?? 0) < (windows ? FirstWindowsVersionWithoutNoInit : FirstVersionWithoutNoInit);
}
