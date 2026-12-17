using System.Globalization;

namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// How many arguments a Miller function takes, as <c>mlr help function</c> shows it after
/// <c>#args=</c>, and the error Miller 6.24.0 gives for a call with any other count.
/// </summary>
public sealed class MillerFunctionArity
{
    private readonly int[] counts;
    private readonly int minimum;
    private readonly int maximum;
    private readonly string text;

    private MillerFunctionArity(int[] counts, int minimum, int maximum, string text)
    {
        this.counts = counts;
        this.minimum = minimum;
        this.maximum = maximum;
        this.text = text;
    }

    /// <summary>Creates the arity of a function that takes exactly <paramref name="count"/> arguments (<c>#args=1</c>).</summary>
    /// <param name="count">The one argument count the function takes.</param>
    /// <returns>The arity.</returns>
    public static MillerFunctionArity Fixed(int count) =>
        new([count], count, count, count.ToString(CultureInfo.InvariantCulture));

    /// <summary>
    /// Creates the arity of a function Miller defines once per argument count (<c>#args=1,2</c>), such as
    /// <c>sec2gmt</c> or unary and binary <c>-</c>.
    /// </summary>
    /// <param name="counts">The argument counts, in ascending order.</param>
    /// <returns>The arity.</returns>
    public static MillerFunctionArity OneOf(params int[] counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        return new(counts, counts[0], counts[^1], string.Join(',', counts));
    }

    /// <summary>Creates the arity of a function that takes from <paramref name="minimum"/> to <paramref name="maximum"/> arguments (<c>#args=1-2</c>).</summary>
    /// <param name="minimum">The fewest arguments.</param>
    /// <param name="maximum">The most arguments.</param>
    /// <returns>The arity.</returns>
    public static MillerFunctionArity Range(int minimum, int maximum) =>
        new([], minimum, maximum, string.Create(CultureInfo.InvariantCulture, $"{minimum}-{maximum}"));

    /// <summary>Creates the arity of a function that takes any number of arguments, at least <paramref name="minimum"/> (<c>#args=variadic</c>).</summary>
    /// <param name="minimum">The fewest arguments: 1 for <c>mapexcept</c> and <c>mapselect</c>, 0 for the rest.</param>
    /// <returns>The arity.</returns>
    public static MillerFunctionArity Variadic(int minimum) => new([], minimum, int.MaxValue, "variadic");

    /// <summary>
    /// Gets the error Miller gives when the function <paramref name="name"/> is called with
    /// <paramref name="argumentCount"/> arguments, or <see langword="null"/> when that count is allowed.
    /// </summary>
    /// <param name="name">The function name, as written in the call.</param>
    /// <param name="argumentCount">The number of arguments in the call.</param>
    /// <returns>Miller's message, without a trailing newline, or <see langword="null"/>.</returns>
    public string? DescribeArgumentCountError(string name, int argumentCount)
    {
        if (this.counts.Length > 1)
        {
            return Array.IndexOf(this.counts, argumentCount) >= 0
                ? null
                : $"mlr: at CST BuildMultipleArityFunctionCallsiteNode: function name not found: {name}";
        }

        if (this.counts.Length == 1)
        {
            return argumentCount == this.minimum ? null : DescribeFixedCountError(name, argumentCount, this.minimum);
        }

        return this.DescribeBoundsError(name, argumentCount);
    }

    /// <summary>Returns the arity as <c>mlr help function</c> shows it after <c>#args=</c>: <c>1</c>, <c>1,2</c>, <c>1-2</c> or <c>variadic</c>.</summary>
    /// <returns>The arity text.</returns>
    public override string ToString() => this.text;

    private static string DescribeFixedCountError(string name, int argumentCount, int expected)
    {
        string noun = argumentCount == 1 ? "argument" : "arguments";
        return string.Create(CultureInfo.InvariantCulture, $"mlr: function {name} invoked with {argumentCount} {noun}; expected {expected}");
    }

    private string? DescribeBoundsError(string name, int argumentCount)
    {
        if (argumentCount < this.minimum)
        {
            return string.Create(CultureInfo.InvariantCulture, $"mlr: function {name} takes minimum argument count {this.minimum}; got {argumentCount}");
        }

        return argumentCount > this.maximum
            ? string.Create(CultureInfo.InvariantCulture, $"mlr: function {name} takes maximum argument count {this.maximum}; got {argumentCount}")
            : null;
    }
}
