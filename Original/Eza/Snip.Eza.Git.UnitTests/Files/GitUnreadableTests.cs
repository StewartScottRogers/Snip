namespace Snip.Eza.Git.Files;

[TestClass]
public sealed class GitUnreadableTests
{
    [TestMethod]
    public void Is_WhatReadingAFileThrows_AndNothingElse()
    {
        Assert.IsTrue(GitUnreadable.Is(new FileNotFoundException()));
        Assert.IsTrue(GitUnreadable.Is(new InvalidDataException()));
        Assert.IsTrue(GitUnreadable.Is(new UnauthorizedAccessException()));
        Assert.IsFalse(GitUnreadable.Is(new ArgumentException("a mistake in the code")));
    }
}
