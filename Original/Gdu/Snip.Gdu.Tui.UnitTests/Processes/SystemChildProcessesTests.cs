using Snip.SideEffects;

namespace Snip.Gdu.Tui.Processes;

[TestClass]
public sealed class SystemChildProcessesTests
{
    [TestMethod]
    public void EveryStart_WhenProgramsAreRefused_StartsNothing()
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-refused-").FullName;
        try
        {
            string marker = Path.Combine(directory, "started");
            ChildProcessRequest request = new(ProgramThatWrites(directory, marker));
            ChildProcessRequest copying = request with { Input = "a path", DiscardsOutput = true };
            SystemChildProcesses processes = new();
            using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

            ChildProcessResult[] results = [processes.RunOnTerminal(request), processes.Run(request), processes.Run(copying), processes.Start(request)];

            foreach (ChildProcessResult result in results)
            {
                Assert.AreEqual($"running '{request.Program}' is not allowed here", result.Failure);
            }

            Assert.IsFalse(File.Exists(marker));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // A program that would start if it were not refused.
    private static string ProgramThatWrites(string directory, string marker)
    {
        string program = Path.Combine(directory, OperatingSystem.IsWindows() ? "write.cmd" : "write.sh");
        File.WriteAllText(program, OperatingSystem.IsWindows() ? $"@echo x> \"{marker}\"\r\n" : $"#!/bin/sh\necho x > '{marker}'\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(program, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        return program;
    }
}
