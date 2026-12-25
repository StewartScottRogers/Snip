namespace Snip.Fd;

/// <summary>Takes away what the shell that runs the tests sets and fd reads, so that the tests give one answer in every shell.</summary>
[TestClass]
public static class ShellVariables
{
    /// <summary>Removes <c>MSYSTEM</c>, with which Git Bash makes fd on Windows print <c>/</c>, from this process.</summary>
    /// <param name="context">Not read.</param>
    [AssemblyInitialize]
    public static void RemoveMsystem(TestContext context) => Environment.SetEnvironmentVariable(FdPathSeparator.MsystemVariable, null);
}
