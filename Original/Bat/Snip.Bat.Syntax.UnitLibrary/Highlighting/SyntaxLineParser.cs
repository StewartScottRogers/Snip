using System.Text.RegularExpressions;
using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Syntax.Highlighting;

/// <summary>
/// Parses lines of one syntax into scope stack changes, carrying the context stack from line to line, as syntect's <c>ParseState</c>
/// (src/parsing/parser.rs): push, pop, set, embed with escape, captures, include, prototype and <c>with_prototype</c>.
/// </summary>
public sealed class SyntaxLineParser
{
    private readonly List<ParseLevel> stack = [];
    private readonly List<int> prototypeStarts = [];

    /// <summary>Initializes a new instance of the <see cref="SyntaxLineParser"/> class at the start of a text in <paramref name="syntax"/>.</summary>
    /// <param name="syntaxes">The linked syntaxes.</param>
    /// <param name="syntax">The syntax of the text; one of <paramref name="syntaxes"/>.</param>
    public SyntaxLineParser(LinkedSyntaxSet syntaxes, SyntaxDefinition syntax)
    {
        ArgumentNullException.ThrowIfNull(syntaxes);
        stack.Add(new ParseLevel(syntaxes.StartOf(syntax), [], null));
    }

    /// <summary>Parses the next line of the text.</summary>
    /// <param name="line">The line, with its line ending as syntect is given it.</param>
    /// <returns>The scope stack changes, in order, each at the character index it applies before.</returns>
    /// <exception cref="SyntaxHighlightingException">A context the definition pushes or sets does not exist.</exception>
    public IReadOnlyList<ScopeStackChange> ParseLine(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        LineParse parse = new(line);
        while (ParseNextToken(parse))
        {
        }

        return parse.Changes;
    }

    private bool ParseNextToken(LineParse parse)
    {
        bool checkPopLoop = parse.NonConsumingPushPosition == parse.Start && parse.NonConsumingPushDepth == stack.Count;
        prototypeStarts.RemoveAll(start => start >= stack.Count);
        PatternMatch? best = FindBestMatch(parse, checkPopLoop);
        if (best is null)
        {
            return false;
        }

        if (best.WouldLoop)
        {
            return AdvanceOneCharacter(parse);
        }

        RecordNonConsumingPush(parse, best);
        parse.Start = best.End;
        if (best.FromWithPrototype)
        {
            prototypeStarts.Add(stack.Count);
        }

        ExecutePattern(parse, best, stack[^1].Context);
        return true;
    }

    private void RecordNonConsumingPush(LineParse parse, PatternMatch best)
    {
        if (best.End == parse.Start && best.Pattern.Operation.Kind == LinkedOperationKind.Push)
        {
            parse.NonConsumingPushPosition = best.End;
            parse.NonConsumingPushDepth = stack.Count + 1;
        }
    }

    private static bool AdvanceOneCharacter(LineParse parse)
    {
        int width = parse.Start < parse.Line.Length - 1 && char.IsSurrogatePair(parse.Line, parse.Start) ? 2 : 1;
        int next = parse.Start + width;
        if (next >= parse.Line.Length)
        {
            return false;
        }

        parse.Start = next;
        return true;
    }

    private PatternMatch? FindBestMatch(LineParse parse, bool checkPopLoop)
    {
        PatternMatch? best = null;
        foreach ((CandidateContext candidate, LinkedPattern pattern) in CandidateContexts().SelectMany(candidate => candidate.Context.MatchPatterns().Select(pattern => (candidate, pattern))))
        {
            PatternMatch? found = MatchBefore(parse, candidate, pattern, best, checkPopLoop);
            if (found is null)
            {
                continue;
            }

            best = found;
            if (found.Match.Index == parse.Start && !found.WouldLoop)
            {
                return best;
            }
        }

        return best;
    }

    private static PatternMatch? MatchBefore(LineParse parse, CandidateContext candidate, LinkedPattern pattern, PatternMatch? best, bool checkPopLoop)
    {
        Match? match = Search(parse, pattern, candidate.Captures);
        if (match is null || match.Index >= (best?.Match.Index ?? int.MaxValue))
        {
            return null;
        }

        bool wouldLoop = checkPopLoop && match.Index + match.Length == parse.Start && pattern.Operation.Kind == LinkedOperationKind.Pop;
        return new PatternMatch(match, pattern, candidate.FromWithPrototype, wouldLoop);
    }

    private IEnumerable<CandidateContext> CandidateContexts()
    {
        int prototypeStart = prototypeStarts.Count == 0 ? 0 : prototypeStarts[^1];
        IEnumerable<CandidateContext> withPrototypes = stack.Skip(prototypeStart)
            .SelectMany(level => level.Prototypes.Select(prototype => new CandidateContext(prototype, true, level.Captures)));
        ParseLevel top = stack[^1];
        IEnumerable<CandidateContext> contextPrototype = top.Context.Prototype is LinkedContext prototype ? [new CandidateContext(prototype, false, null)] : [];
        return withPrototypes.Concat(contextPrototype).Append(new CandidateContext(top.Context, false, top.Captures));
    }

    private static Match? Search(LineParse parse, LinkedPattern pattern, Match? captures)
    {
        if (TryReadCache(parse, pattern, out Match? cached))
        {
            return cached;
        }

        Match? substituteFrom = pattern.HasBackreferences ? captures : null;
        Match match = RegexFor(pattern, substituteFrom).Match(parse.Line, parse.Start);
        Match? found = DoesSomething(match, pattern) ? match : null;
        if (substituteFrom is null)
        {
            StoreInCache(parse, pattern, match, found);
        }

        return found;
    }

    private static Regex RegexFor(LinkedPattern pattern, Match? substituteFrom)
        => substituteFrom is null ? pattern.Regex.Regex : BackreferenceSubstitution.Substitute(pattern.Regex.Source, substituteFrom).Regex;

    private static void StoreInCache(LineParse parse, LinkedPattern pattern, Match match, Match? found)
    {
        if (found is not null || !match.Success)
        {
            parse.SearchCache[pattern] = found;
        }
    }

    private static bool TryReadCache(LineParse parse, LinkedPattern pattern, out Match? cached)
        => parse.SearchCache.TryGetValue(pattern, out cached) && (cached is null || cached.Index >= parse.Start);

    private static bool DoesSomething(Match match, LinkedPattern pattern)
        => match.Success && (match.Length > 0 || pattern.Operation.Kind != LinkedOperationKind.None);

    private void ExecutePattern(LineParse parse, PatternMatch best, LinkedContext current)
    {
        LinkedPattern pattern = best.Pattern;
        IReadOnlyList<LinkedContext> targets = pattern.Operation.RequireContexts();
        int start = best.Match.Index;
        MetaScopeChanges.AddBeforeMatch(start, current, pattern.Operation.Kind, targets, parse.Changes);
        parse.Changes.AddRange(pattern.Scope.Select(scope => new ScopeStackChange(start, new PushScopeOperation(scope))));
        AddCaptureChanges(best.Match, pattern.Captures, parse.Changes);
        if (pattern.Scope.Count > 0)
        {
            parse.Changes.Add(new ScopeStackChange(best.End, new PopScopesOperation(pattern.Scope.Count)));
        }

        if (pattern.Operation.Kind == LinkedOperationKind.Pop)
        {
            MetaScopeChanges.AddAfterPop(best.End, [.. PoppedContexts(pattern.Operation.PopCount)], parse.Changes);
        }
        else
        {
            MetaScopeChanges.AddAfterPushOrSet(best.End, current, pattern.Operation.Kind, targets, parse.Changes);
        }

        PerformOperation(best.Match, pattern, targets);
    }

    private int PoppableCount(int count) => Math.Min(count, stack.Count - 1);

    private IEnumerable<LinkedContext> PoppedContexts(int count)
        => Enumerable.Range(1, PoppableCount(count)).Select(depth => stack[^depth].Context);

    private static void AddCaptureChanges(Match match, IReadOnlyDictionary<int, IReadOnlyList<string>> captures, List<ScopeStackChange> changes)
    {
        IEnumerable<(int Index, int Order, ScopeStackOperation Operation)> ordered = captures
            .SelectMany(capture => CaptureChanges(match.Groups[capture.Key], capture.Value))
            .OrderBy(item => item.Index)
            .ThenBy(item => item.Order);
        changes.AddRange(ordered.Select(item => new ScopeStackChange(item.Index, item.Operation)));
    }

    private static IEnumerable<(int Index, int Order, ScopeStackOperation Operation)> CaptureChanges(Group group, IReadOnlyList<string> scopes)
    {
        if (!group.Success || group.Length == 0)
        {
            return [];
        }

        return scopes.Select(scope => (group.Index, -group.Length, (ScopeStackOperation)new PushScopeOperation(scope)))
            .Append((group.Index + group.Length, int.MinValue, new PopScopesOperation(scopes.Count)));
    }

    private void PerformOperation(Match match, LinkedPattern pattern, IReadOnlyList<LinkedContext> targets)
    {
        switch (pattern.Operation.Kind)
        {
            case LinkedOperationKind.Pop:
                int popped = PoppableCount(pattern.Operation.PopCount);
                stack.RemoveRange(stack.Count - popped, popped);
                break;
            case LinkedOperationKind.Push:
                PushLevels(match, pattern, targets, []);
                break;
            case LinkedOperationKind.Set:
                IReadOnlyList<LinkedContext> keptPrototypes = stack[^1].Prototypes;
                stack.RemoveAt(stack.Count - 1);
                PushLevels(match, pattern, targets, keptPrototypes);
                break;
        }
    }

    private void PushLevels(Match match, LinkedPattern pattern, IReadOnlyList<LinkedContext> targets, IReadOnlyList<LinkedContext> keptPrototypes)
    {
        for (int index = 0; index < targets.Count; index++)
        {
            List<LinkedContext> prototypes = PrototypesFor(index, targets.Count, pattern, keptPrototypes);
            stack.Add(new ParseLevel(targets[index], prototypes, UsesBackreferences(targets[index], prototypes) ? match : null));
        }
    }

    private static List<LinkedContext> PrototypesFor(int index, int count, LinkedPattern pattern, IReadOnlyList<LinkedContext> keptPrototypes)
    {
        List<LinkedContext> prototypes = index == 0 ? [.. keptPrototypes] : [];
        if (index == count - 1 && pattern.WithPrototype is LinkedContext withPrototype)
        {
            prototypes.Add(withPrototype);
        }

        return prototypes;
    }

    private static bool UsesBackreferences(LinkedContext target, List<LinkedContext> prototypes)
        => target.UsesBackreferences || prototypes.Any(prototype => prototype.UsesBackreferences);
}
