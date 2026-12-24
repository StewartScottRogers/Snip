namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>
/// Thrown when <c>==</c> or <c>!=</c> meets two array elements whose own comparison gives an error, such as a funct
/// beside anything. mlr 6.24.0 then writes <see cref="Exception.Message"/> and a newline on standard error, without its
/// usual <c>mlr: </c>, and exits with status 1; the evaluator does the same.
/// </summary>
public sealed class MillerArrayComparisonException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="MillerArrayComparisonException"/> class with mlr's line.</summary>
    public MillerArrayComparisonException()
        : this("Internal coding error detected at file cmp.go line 252")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerArrayComparisonException"/> class.</summary>
    /// <param name="message">The error line, without a newline.</param>
    public MillerArrayComparisonException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerArrayComparisonException"/> class.</summary>
    /// <param name="message">The error line, without a newline.</param>
    /// <param name="innerException">The error behind it.</param>
    public MillerArrayComparisonException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
