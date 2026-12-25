using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.Versioning;
using Snip.Gdu.Scanner;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>What only Linux and macOS do, in a temporary directory. The words were measured from gdu 6.0.0 on Linux.</summary>
[TestClass]
[UnsupportedOSPlatform("windows")]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
public sealed class UnixViewedFilesTests
{
    private readonly string top = Directory.CreateTempSubdirectory("snip-gdu-view-").FullName;
    private readonly UnixViewedFiles files = new();

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(top, recursive: true);

    [TestMethod]
    public void Open_AFileOrALinkToOne_IsItsContentThoughItIsDeleted()
    {
        string path = PathOf("f");
        File.WriteAllText(path, "one\n");
        File.CreateSymbolicLink(PathOf("link"), "f");
        using ViewedFile file = new(files, PathOf("link"));
        using Stream opened = files.Open(path).Content!;

        Assert.AreEqual("one", file.ReadPart().Lines.Single());
        File.Delete(path);

        using StreamReader reader = new(opened);
        Assert.AreEqual("one\n", reader.ReadToEnd());
    }

    [TestMethod]
    public void Open_WhatIsNotThere_IsGosError()
    {
        File.CreateSymbolicLink(PathOf("broken"), "nowhere");
        File.CreateSymbolicLink(PathOf("loop"), "loop");

        Assert.AreEqual($"stat {PathOf("gone")}: no such file or directory", files.Open(PathOf("gone")).Failure);
        Assert.AreEqual($"stat {PathOf("broken")}: no such file or directory", files.Open(PathOf("broken")).Failure);
        Assert.AreEqual($"stat {PathOf("loop")}: too many levels of symbolic links", files.Open(PathOf("loop")).Failure);
    }

    [TestMethod]
    public void Open_APathHoldingNul_OpensNoOtherFile()
    {
        File.WriteAllText(PathOf("f"), "one");

        Assert.AreEqual($"stat {PathOf("f")}\0x: invalid argument", files.Open($"{PathOf("f")}\0x").Failure);
    }

    [TestMethod]
    public void Open_AFileItMayNotRead_IsGosError()
    {
        if (Environment.IsPrivilegedProcess)
        {
            Assert.Inconclusive("Permissions do not bind root.");
        }

        File.WriteAllText(PathOf("f"), "one");
        File.SetUnixFileMode(PathOf("f"), UnixFileMode.None);

        Assert.AreEqual($"open {PathOf("f")}: permission denied", files.Open(PathOf("f")).Failure);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Open_WhatIsNoRegularFile_IsNotOpened()
    {
        using Process mkfifo = Process.Start("mkfifo", [PathOf("pipe")]);
        mkfifo.WaitForExit();
        using Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        socket.Bind(new UnixDomainSocketEndPoint(PathOf("socket")));
        File.CreateSymbolicLink(PathOf("device"), "/dev/zero");
        File.CreateSymbolicLink(PathOf("pipelink"), "pipe");

        foreach (string path in (string[])[top, PathOf("pipe"), PathOf("pipelink"), PathOf("socket"), PathOf("device"), "/dev/null"])
        {
            Assert.AreSame(ViewedFileOpening.NotRegular, files.Open(path), path);
        }
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    public void Open_ANameThatIsNotUtf8_IsThatFileAndNoOther()
    {
        File.WriteAllText(PathOf("bad\uFFFD"), "another file");
        RunShell("printf 'this file' > \"$1/$(printf 'bad\\377')\"");

        ViewedFileOpening opening = files.Open($"{top}/{PathBytes.TextOf([.. "bad"u8, 0xFF])}");

        // .NET cannot name the file to delete it.
        RunShell("rm \"$1\"/bad*");
        using StreamReader reader = new(opening.Content!);
        Assert.AreEqual("this file", reader.ReadToEnd());
    }

    [TestMethod]
    public void ReasonOf_ADirectoryRead_IsTheSystemsInLowerCase()
    {
        IOException failure = new("message", 21);

        Assert.AreEqual("is a directory", files.ReasonOf(failure));
        Assert.AreEqual("input/output error", files.ReasonOf(new IOException("message")));
    }

    private void RunShell(string command)
    {
        using Process shell = Process.Start("sh", ["-c", command, "sh", top]);
        shell.WaitForExit();
    }

    private string PathOf(string name) => Path.Join(top, name);
}
