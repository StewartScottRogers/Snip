using System.Globalization;
using System.Text;

namespace Snip.Fzf.Process.IntegrationTests;

/// <summary>Finds a test's own processes in <c>/proc</c> by a variable set in the environment they inherited.</summary>
internal static class LinuxProcesses
{
    /// <summary>Waits until so many <c>sleep</c> processes run with the variable.</summary>
    /// <param name="variable">The variable, as <c>NAME=value</c>, with a value no other process has.</param>
    /// <param name="count">How many.</param>
    /// <param name="isAll">Whether nothing else may run with it, such as the shell.</param>
    /// <param name="cancellationToken">Ends the wait when the test's time is up.</param>
    public static async Task WaitForSleepsAsync(string variable, int count, bool isAll, CancellationToken cancellationToken)
    {
        while (true)
        {
            List<(int Id, string Name)> running = RunningWith(variable);
            int sleeps = running.Count(process => process.Name == "sleep");
            if (sleeps == count && (!isAll || running.Count == count))
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
        }
    }

    /// <summary>Lists the processes that run with the variable. One that has ended but was not reaped has no environment any more.</summary>
    /// <param name="variable">The variable, as <c>NAME=value</c>.</param>
    /// <returns>Their IDs and program names.</returns>
    public static List<(int Id, string Name)> RunningWith(string variable)
    {
        List<(int Id, string Name)> found = [];
        foreach (string directory in Directory.EnumerateDirectories("/proc"))
        {
            if (!int.TryParse(Path.GetFileName(directory), CultureInfo.InvariantCulture, out int id))
            {
                continue;
            }

            try
            {
                string environment = Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(directory, "environ")));
                if (environment.Split('\0').Contains(variable))
                {
                    found.Add((id, File.ReadAllText(Path.Combine(directory, "comm")).TrimEnd()));
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // It ended meanwhile, or belongs to another user.
            }
        }

        return found;
    }

    /// <summary>Whether a process is there at all, also one that has ended and was not reaped.</summary>
    /// <param name="id">Its ID.</param>
    public static bool Exists(int id) => Directory.Exists(string.Create(CultureInfo.InvariantCulture, $"/proc/{id}"));
}
