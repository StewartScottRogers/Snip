using Snip.Command.Abstractions;

namespace Snip.Duff;

/// <summary>One run of <see cref="DuffCommand"/> with its exit code and captured streams.</summary>
internal sealed record DuffRun(int ExitCode, string Output, string Error)
{
    public static DuffRun Of(FakeDuffFileSystem fileSystem, string input, params string[] arguments) =>
        Of(new DuffCommand(fileSystem, fileSystem), input, arguments);

    public static DuffRun Of(DuffCommand command, string input, params string[] arguments)
    {
        using StringReader reader = new(input);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = command.Run(new SnipInvocation(arguments, reader, output, error, CancellationToken.None));
        return new DuffRun(exitCode, output.ToString(), error.ToString());
    }

    public static DuffRun Of(params string[] arguments) => Of(new FakeDuffFileSystem(), string.Empty, arguments);
}
