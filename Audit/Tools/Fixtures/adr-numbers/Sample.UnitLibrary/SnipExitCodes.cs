namespace Sample;

// Fixture for Find-AdrNumberMismatches.ps1 -SelfTest: the exit codes the scan maps names to.
public static class SnipExitCodes
{
    public const int Success = 0;
    public const int NotFound = 6;
    public const int Unreadable = 7;
    public const int BadInput = 8;
}
