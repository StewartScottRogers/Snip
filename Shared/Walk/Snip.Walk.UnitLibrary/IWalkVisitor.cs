using Snip.Ignore;

namespace Snip.Walk;

/// <summary>
/// Receives what a walk finds. A parallel walk calls it from several threads at once; a walk with
/// <see cref="WalkOptions.NameOrder"/> makes one call at a time. An exception it throws stops the walk and reaches the
/// caller.
/// </summary>
public interface IWalkVisitor
{
    /// <summary>Receives an entry. A directory comes before its contents.</summary>
    /// <param name="entry">The entry.</param>
    WalkAction VisitEntry(WalkEntry entry);

    /// <summary>Receives a path the walk could not use.</summary>
    /// <param name="problem">The problem.</param>
    void VisitProblem(WalkProblem problem);

    /// <summary>Receives a problem in an ignore file, before the contents of the directory it applies to.</summary>
    /// <param name="error">The problem.</param>
    void VisitIgnoreFileError(IgnoreFileError error);
}
