namespace Snip.Fzf.Actions.Registry;

/// <summary>The context is a typed bag: each group asks for its own service interface.</summary>
[TestClass]
public sealed class FzfActionContextTests
{
    private interface IQueryService
    {
        string Query { get; }
    }

    private sealed record QueryService(string Query) : IQueryService;

    [TestMethod]
    public void Get_GivesTheServiceProvidedAsThatType()
    {
        FzfActionContext context = new();
        QueryService service = new("abc");
        context.Provide<IQueryService>(service);

        Assert.AreSame(service, context.Get<IQueryService>());
    }

    [TestMethod]
    public void Provide_ReplacesAnEarlierServiceOfTheSameType()
    {
        FzfActionContext context = new();
        context.Provide<IQueryService>(new QueryService("old"));
        context.Provide<IQueryService>(new QueryService("new"));

        Assert.AreEqual("new", context.Get<IQueryService>().Query);
    }

    [TestMethod]
    public void Get_OfAnUnregisteredService_SaysWhichTypeIsMissing()
    {
        FzfActionContext context = new();

        InvalidOperationException error = Assert.ThrowsExactly<InvalidOperationException>(() => context.Get<IQueryService>());

        Assert.AreEqual(
            $"The fzf action context has no {typeof(IQueryService).FullName}: the finder must provide one before running an action that needs it.",
            error.Message);
    }

    [TestMethod]
    public void Provide_RefusesNoService() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfActionContext().Provide<IQueryService>(null!));
}
