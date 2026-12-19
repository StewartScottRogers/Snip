using Snip.Jq.Evaluator.UnitTests.Core;

namespace Snip.Jq.Evaluator.UnitTests.Engine;

/// <summary>
/// Runs a program with the core builtins on a new thread with .NET's default stack size (as a host's thread has), so
/// a test fails, rather than the test host crashing silently, only by a wrong answer: a stack overflow would end the
/// whole test run, which is the failure these tests guard against.
/// </summary>
internal static class DefaultStackRunner
{
    public static string Run(string program, string input = "null")
    {
        string? output = null;
        Exception? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                output = CoreProgramRunner.Run(program, input);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        Assert.IsNull(failure, failure?.ToString());
        return output!;
    }
}
