namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>Where a redirected statement's output handlers write.</summary>
internal enum DslRedirectKind
{
    /// <summary><c>&gt; "file"</c>: the file, truncated when first written.</summary>
    Write,

    /// <summary><c>&gt;&gt; "file"</c>: the file, appended to.</summary>
    Append,

    /// <summary><c>| "command"</c>: the command's standard input.</summary>
    Pipe,

    /// <summary><c>&gt; stdout</c> from <c>tee</c> or <c>emit</c>: standard output when the stream ends.</summary>
    StandardOutput,

    /// <summary><c>&gt; stderr</c> from <c>tee</c> or <c>emit</c>: standard error when the stream ends.</summary>
    StandardError,
}
