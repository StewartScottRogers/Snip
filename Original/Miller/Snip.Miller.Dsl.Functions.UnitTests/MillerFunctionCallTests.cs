namespace Snip.Miller.Dsl.Functions;

[TestClass]
public sealed class MillerFunctionCallTests
{
    [TestMethod]
    public void Constructor_NoCallbacks_ExposesNameArgumentsAndContext()
    {
        MillerFunctionContext context = MillerFunctionContextTests.CreateContext();
        MillerValue[] arguments = [MillerValue.FromInt(1)];

        MillerFunctionCall call = new("strlen", arguments, context);

        Assert.AreEqual("strlen", call.Name);
        Assert.AreSame(arguments, call.Arguments);
        Assert.AreSame(context, call.Context);
        Assert.IsFalse(call.TryGetCallback(0, out MillerFunctionCallback? callback));
        Assert.IsNull(callback);
    }

    [TestMethod]
    public void TryGetCallback_FunctionLiteralArgument_CallsBackIntoTheEvaluator()
    {
        MillerFunctionCallback doubler = arguments => MillerValue.FromInt(arguments[0].IntValue * 2);
        MillerFunctionCall call = new("apply", [MillerValue.FromArray([]), MillerValue.Absent], new Dictionary<int, MillerFunctionCallback> { [1] = doubler }, MillerFunctionContextTests.CreateContext());

        bool found = call.TryGetCallback(1, out MillerFunctionCallback? callback);

        Assert.IsTrue(found);
        Assert.AreEqual(14L, callback!([MillerValue.FromInt(7)]).IntValue);
        Assert.IsFalse(call.TryGetCallback(0, out _));
    }

    [TestMethod]
    public void Constructor_NullArgument_Throws()
    {
        MillerFunctionContext context = MillerFunctionContextTests.CreateContext();
        Dictionary<int, MillerFunctionCallback> callbacks = [];

        Assert.ThrowsExactly<ArgumentNullException>(() => new MillerFunctionCall(null!, [], callbacks, context));
        Assert.ThrowsExactly<ArgumentNullException>(() => new MillerFunctionCall("f", null!, callbacks, context));
        Assert.ThrowsExactly<ArgumentNullException>(() => new MillerFunctionCall("f", [], null!, context));
        Assert.ThrowsExactly<ArgumentNullException>(() => new MillerFunctionCall("f", [], callbacks, null!));
    }
}
