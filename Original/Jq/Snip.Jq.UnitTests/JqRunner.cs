using Snip.Command.Abstractions;

namespace Snip.Jq;

/// <summary>Runs <c>snip json</c> over fakes: an in-memory disk, a given environment, Linux or Windows, a fixed clock.</summary>
internal static class JqRunner
{
    public static (int ExitCode, string Output, string Error) Run(
        string[] arguments,
        string standardInput = "",
        FakeJqFiles? files = null,
        bool windows = false,
        Dictionary<string, string>? environment = null)
    {
        JqCommand command = new(System(files ?? new FakeJqFiles(), windows, environment ?? []));
        using StringReader input = new(standardInput);
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = command.Run(new SnipInvocation(arguments, input, output, error, CancellationToken.None));

        return (exitCode, output.ToString(), error.ToString());
    }

    public static JqSystem System(FakeJqFiles files, bool windows, Dictionary<string, string> environment)
    {
        return new JqSystem(
            name => environment.GetValueOrDefault(name),
            () => environment,
            files,
            windows,
            windows ? "win-x64" : "linux-x64",
            "/opt/snip",
            new FixedClock());
    }

    private sealed class FixedClock : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
    }
}
