using System.Collections;
using Snip.Miller.Dsl.Evaluator;

namespace Snip.Miller;

/// <summary>
/// The environment variables of one run: a copy of the process's, taken when the run starts. The main flags read it
/// (<c>MLRRC</c>, <c>HOME</c>, <c>MLR_OFMT</c>, <c>TZ</c>), the DSL's <c>ENV</c> and <c>--tz</c> change it, and the
/// programs the run starts get it. mlr changes its own process, which ends with the run; the process snip runs in may
/// run more commands, at the same time too, so it is never changed (ADR-0282).
/// </summary>
internal sealed class MillerRunEnvironment : IDslEnvironmentVariables
{
    private readonly Dictionary<string, string> variables;
    private readonly bool onWindows;

    /// <summary>Copies the variables.</summary>
    /// <param name="variables">The variables to start with.</param>
    /// <param name="onWindows">Whether names differ only by more than letter case, as on Windows.</param>
    public MillerRunEnvironment(IDictionary variables, bool onWindows)
    {
        this.onWindows = onWindows;
        this.variables = new(onWindows ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        foreach (DictionaryEntry variable in variables)
        {
            this.variables[(string)variable.Key] = (string)variable.Value!;
        }
    }

    /// <summary>Copies the process's variables as they are now.</summary>
    /// <returns>The copy.</returns>
    public static MillerRunEnvironment CopyOfThisProcess() => new(Environment.GetEnvironmentVariables(), OperatingSystem.IsWindows());

    /// <inheritdoc/>
    public string? Get(string name) => this.variables.GetValueOrDefault(name);

    /// <inheritdoc/>
    /// <exception cref="MillerDslException">The operating system takes no such variable, with mlr's message.</exception>
    public void Set(string name, string value)
    {
        if (this.Refusal(name, value) is string reason)
        {
            throw new MillerDslException($"mlr: setenv: {reason}\n") { WritesEarlierOutput = true };
        }

        this.variables[name] = value;
    }

    /// <inheritdoc/>
    public void Unset(string name) => this.variables.Remove(name);

    /// <summary>Replaces a child process's variables with the run's.</summary>
    /// <param name="childVariables">The child's variables.</param>
    public void CopyTo(IDictionary<string, string?> childVariables)
    {
        childVariables.Clear();
        foreach ((string name, string value) in this.variables)
        {
            childVariables[name] = value;
        }
    }

    /// <summary>Why Go's <c>os.Setenv</c> refuses the variable, or <see langword="null"/> when it does not.</summary>
    private string? Refusal(string name, string value)
    {
        if (name.Contains('\0', StringComparison.Ordinal) || value.Contains('\0', StringComparison.Ordinal))
        {
            return "invalid argument";
        }

        if (!name.Contains('=', StringComparison.Ordinal))
        {
            return null;
        }

        return this.onWindows ? "The parameter is incorrect." : "invalid argument";
    }
}
