namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>Which verb a DSL program belongs to, which changes what a bare boolean does and what is allowed.</summary>
internal enum DslProgramKind
{
    /// <summary><c>put</c>: a bare boolean is evaluated and ignored; the <c>filter</c> keyword decides.</summary>
    Put,

    /// <summary><c>filter</c>: the last bare boolean decides; the <c>filter</c> keyword is refused.</summary>
    Filter,
}
