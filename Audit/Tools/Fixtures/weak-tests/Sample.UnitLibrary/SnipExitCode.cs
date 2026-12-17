namespace Sample;

// Fixture for Find-WeakTests.ps1 -SelfTest: the exit codes the scan maps names to.
public enum SnipExitCode
{
    Ok = 0,
    CouldntConnect = 7,
    WriteError = 23,
    ReadError = 26,
}
