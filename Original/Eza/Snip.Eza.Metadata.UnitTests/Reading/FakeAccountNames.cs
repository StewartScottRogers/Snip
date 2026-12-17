using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Metadata.UnitTests.Reading;

/// <summary>Names user 501 "stewart" and group 20 "staff"; every other ID has no name.</summary>
internal sealed class FakeAccountNames : IAccountNames
{
    public string? UserName(uint userId) => userId == 501 ? "stewart" : null;

    public string? GroupName(uint groupId) => groupId == 20 ? "staff" : null;
}
