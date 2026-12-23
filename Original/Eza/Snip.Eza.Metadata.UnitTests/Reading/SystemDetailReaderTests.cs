using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Metadata.UnitTests.Reading;

/// <summary>The system readers behind <c>-X</c>, <c>-@</c> and <c>-M</c>.</summary>
[TestClass]
public sealed class SystemDetailReaderTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Read_OnWindows_GivesNoAttributesAndNoMounts()
    {
        Assert.IsEmpty(new SystemExtendedAttributeReader().Read(Path.GetTempPath(), followLink: false));
        Assert.IsEmpty(new SystemMountPointReader().Read());
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Read_MountsOffWindows_HoldTheRoot() =>
        Assert.IsTrue(new SystemMountPointReader().Read().Any(mount => mount.Path == "/" && mount.FileSystemType.Length > 0));

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Read_AttributesOffWindows_OfAPlainFileAndAMissingOneAreNone()
    {
        string path = Path.Join(Path.GetTempPath(), "snip-eza-attributes-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(path, string.Empty);
        try
        {
            Assert.IsFalse(new SystemExtendedAttributeReader().Read(path, followLink: true).Any(attribute => attribute.Name == "user.snip"));
            Assert.IsEmpty(new SystemExtendedAttributeReader().Read(path + "-missing", followLink: false));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Read_LinkTargetsOffWindows_AreTheFileOrNullForABrokenLink()
    {
        string directory = Path.Join(Path.GetTempPath(), "snip-eza-links-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Join(directory, "target"), "hello");
            File.CreateSymbolicLink(Path.Join(directory, "link"), "target");
            File.CreateSymbolicLink(Path.Join(directory, "broken"), "missing");
            SystemLinkTargetMetadataReader reader = new();

            EntryMetadata? target = reader.Read(Path.Join(directory, "link"));

            Assert.AreEqual(EntryKind.File, target?.Kind);
            Assert.AreEqual(5L, target?.Length);
            Assert.IsNotNull(target?.LinkCount);
            Assert.IsNull(reader.Read(Path.Join(directory, "broken")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
