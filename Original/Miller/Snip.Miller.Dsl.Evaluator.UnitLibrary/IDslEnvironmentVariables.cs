namespace Snip.Miller.Dsl.Evaluator;

/// <summary>The process environment the DSL's <c>ENV</c> map reads and writes.</summary>
public interface IDslEnvironmentVariables
{
    /// <summary>Reads a variable.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The value, or <see langword="null"/> when it is not set.</returns>
    string? Get(string name);

    /// <summary>Sets a variable (<c>ENV["X"] = "y"</c>).</summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The value.</param>
    void Set(string name, string value);

    /// <summary>Removes a variable (<c>unset ENV["X"]</c>).</summary>
    /// <param name="name">The name.</param>
    void Unset(string name);
}
