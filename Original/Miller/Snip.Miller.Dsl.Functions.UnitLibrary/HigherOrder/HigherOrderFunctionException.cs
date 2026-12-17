namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>
/// Thrown when a higher-order function meets what makes mlr 6.24.0 stop: a second argument that is not a
/// function, or a function literal that returns what the function cannot use. Miller prints the message
/// on stderr and exits 1; the evaluator does the same with <see cref="DescribeFor"/>.
/// </summary>
public sealed class HigherOrderFunctionException : Exception
{
    private readonly string? comparatorReturnedText;

    /// <summary>Initializes a new instance of the <see cref="HigherOrderFunctionException"/> class.</summary>
    public HigherOrderFunctionException()
        : this("mlr: a higher-order function failed.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HigherOrderFunctionException"/> class.</summary>
    /// <param name="message">Miller's message, without a trailing newline.</param>
    public HigherOrderFunctionException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HigherOrderFunctionException"/> class.</summary>
    /// <param name="message">Miller's message, without a trailing newline.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public HigherOrderFunctionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    private HigherOrderFunctionException(string message, string comparatorReturnedText)
        : base(message) => this.comparatorReturnedText = comparatorReturnedText;

    /// <summary>
    /// Returns the line Miller prints on stderr, without a trailing newline. Only <c>sort</c>'s
    /// "returned non-number" message names the function literal, which this library cannot see.
    /// </summary>
    /// <param name="callbackName">
    /// The function literal's name as Miller prints it: a named function's name, or
    /// <c>function-literal-000001</c> numbered in the order the program's literals were parsed.
    /// </param>
    /// <returns>Miller's message.</returns>
    public string DescribeFor(string callbackName) =>
        this.comparatorReturnedText is null
            ? this.Message
            : $"mlr: sort: comparator function \"{callbackName}\" returned non-number \"{this.comparatorReturnedText}\".";

    /// <summary>Creates the exception for a <c>sort</c> comparator that returned something other than a number.</summary>
    /// <param name="returnedText">The returned value as Miller prints it.</param>
    /// <returns>The exception; its <see cref="Exception.Message"/> leaves the comparator's name out.</returns>
    internal static HigherOrderFunctionException ComparatorReturnedNonNumber(string returnedText) =>
        new($"mlr: sort: comparator function returned non-number \"{returnedText}\".", returnedText);
}
