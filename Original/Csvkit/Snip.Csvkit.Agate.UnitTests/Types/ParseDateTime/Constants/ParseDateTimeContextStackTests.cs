using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

/// <summary>Pins parsedatetime 2.6's <c>context.py</c> <c>pdtContextStack</c>.</summary>
[TestClass]
public sealed class ParseDateTimeContextStackTests
{
    /// <summary><c>push</c>, <c>last</c>, <c>pop</c> and <c>isEmpty</c>; <c>pop</c> on an empty stack returns None.</summary>
    [TestMethod]
    public void PushPopLast_WorkAsAStack()
    {
        ParseDateTimeContextStack stack = new();
        ParseDateTimeContext first = new(1);
        ParseDateTimeContext second = new(2);

        Assert.IsTrue(stack.IsEmpty());
        stack.Push(first);
        stack.Push(second);

        Assert.IsFalse(stack.IsEmpty());
        Assert.AreSame(second, stack.Last());
        Assert.AreSame(second, stack.Pop());
        Assert.AreSame(first, stack.Pop());
        Assert.IsNull(stack.Pop());
    }

    /// <summary>context.py line 37 <c>last</c>: an empty stack raises <c>RuntimeError('context stack is empty')</c>.</summary>
    [TestMethod]
    public void Last_EmptyStack_RaisesRuntimeError()
    {
        PythonException exception = Assert.ThrowsExactly<PythonException>(() => new ParseDateTimeContextStack().Last());

        Assert.AreEqual("RuntimeError", exception.TypeName);
        Assert.AreEqual("context stack is empty", exception.Message);
    }

    /// <summary>The stack lives in a <c>threading.local</c>: another thread sees it empty.</summary>
    [TestMethod]
    public void Stack_AnotherThread_SeesItEmpty()
    {
        ParseDateTimeContextStack stack = new();
        stack.Push(new ParseDateTimeContext());
        bool emptyOnOtherThread = false;

        Thread thread = new(() => emptyOnOtherThread = stack.IsEmpty());
        thread.Start();
        thread.Join();

        Assert.IsTrue(emptyOnOtherThread);
        Assert.IsFalse(stack.IsEmpty());
    }
}
