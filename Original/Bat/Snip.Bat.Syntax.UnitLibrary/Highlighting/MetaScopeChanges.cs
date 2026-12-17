namespace Snip.Bat.Syntax.Highlighting;

/// <summary>The meta scope changes around a match that pushes, sets or pops, as syntect's <c>push_meta_ops</c>.</summary>
internal static class MetaScopeChanges
{
    /// <summary>Adds the changes that apply at the start of the match.</summary>
    /// <param name="index">The start of the match.</param>
    /// <param name="current">The context on top of the stack.</param>
    /// <param name="kind">What the match does to the stack.</param>
    /// <param name="targets">The contexts a push or set puts on the stack.</param>
    /// <param name="changes">The changes to add to.</param>
    public static void AddBeforeMatch(int index, LinkedContext current, LinkedOperationKind kind, IReadOnlyList<LinkedContext> targets, List<ScopeStackChange> changes)
    {
        if (kind == LinkedOperationKind.Pop)
        {
            AddPop(index, current.MetaContentScope.Count, changes);
            return;
        }

        if (kind == LinkedOperationKind.Set)
        {
            AddRestoreIfCleared(index, current, changes);
        }

        foreach (LinkedContext target in targets)
        {
            AddClearIf(kind == LinkedOperationKind.Push, index, target, changes);
            AddPushes(index, target.MetaScope, changes);
        }
    }

    /// <summary>Adds the changes that apply at the end of a match that pops: each popped context's remaining meta scopes go, and its cleared scopes come back.</summary>
    /// <param name="index">The end of the match.</param>
    /// <param name="popped">The contexts popped, top first.</param>
    /// <param name="changes">The changes to add to.</param>
    public static void AddAfterPop(int index, IReadOnlyList<LinkedContext> popped, List<ScopeStackChange> changes)
    {
        for (int depth = 0; depth < popped.Count; depth++)
        {
            LinkedContext context = popped[depth];
            AddPop(index, context.MetaScope.Count + (depth == 0 ? 0 : context.MetaContentScope.Count), changes);
            AddRestoreIfCleared(index, context, changes);
        }
    }

    /// <summary>Adds the changes that apply at the end of a match that pushes or sets: meta scopes are pushed again with the meta content scopes after them.</summary>
    /// <param name="index">The end of the match.</param>
    /// <param name="current">The context on top of the stack before the match.</param>
    /// <param name="kind">What the match does to the stack.</param>
    /// <param name="targets">The contexts a push or set puts on the stack.</param>
    /// <param name="changes">The changes to add to.</param>
    public static void AddAfterPushOrSet(int index, LinkedContext current, LinkedOperationKind kind, IReadOnlyList<LinkedContext> targets, List<ScopeStackChange> changes)
    {
        bool isSet = kind == LinkedOperationKind.Set;
        if (!Repushes(current, isSet, targets))
        {
            return;
        }

        int currentScopes = isSet ? current.MetaContentScope.Count + current.MetaScope.Count : 0;
        AddPop(index, targets.Sum(target => target.MetaScope.Count) + currentScopes, changes);
        foreach (LinkedContext target in targets)
        {
            AddClearIf(isSet, index, target, changes);
            AddPushes(index, target.MetaScope, changes);
            AddPushes(index, target.MetaContentScope, changes);
        }
    }

    private static bool Repushes(LinkedContext current, bool isSet, IReadOnlyList<LinkedContext> targets)
        => (isSet && current.MetaScope.Count + current.MetaContentScope.Count > 0) || targets.Any(target => TargetRepushes(target, isSet));

    private static bool TargetRepushes(LinkedContext target, bool isSet)
        => target.MetaContentScope.Count > 0 || (isSet && target.Clear is not null);

    private static void AddClearIf(bool applies, int index, LinkedContext target, List<ScopeStackChange> changes)
    {
        if (applies && target.Clear is not null)
        {
            changes.Add(new ScopeStackChange(index, target.Clear));
        }
    }

    private static void AddRestoreIfCleared(int index, LinkedContext context, List<ScopeStackChange> changes)
    {
        if (context.Clear is not null)
        {
            changes.Add(new ScopeStackChange(index, RestoreScopesOperation.Instance));
        }
    }

    private static void AddPop(int index, int count, List<ScopeStackChange> changes)
    {
        if (count > 0)
        {
            changes.Add(new ScopeStackChange(index, new PopScopesOperation(count)));
        }
    }

    private static void AddPushes(int index, IReadOnlyList<string> scopes, List<ScopeStackChange> changes)
        => changes.AddRange(scopes.Select(scope => new ScopeStackChange(index, new PushScopeOperation(scope))));
}
