namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>The Linux system calls <see cref="ExtentMapReader"/> makes.</summary>
internal interface IExtentMapCalls
{
    /// <summary>Opens a file to read it, without following a symbolic link or waiting for anything.</summary>
    /// <param name="path">The file's absolute path.</param>
    /// <returns>Its descriptor, or a negative number when the system refuses.</returns>
    int Open(string path);

    /// <summary>Sends an <c>FS_IOC_FIEMAP</c> request, which the kernel answers in place.</summary>
    /// <param name="descriptor">The open file.</param>
    /// <param name="request">The request, laid out by <see cref="ExtentMapRequest"/>.</param>
    /// <returns>0, or the system's error number.</returns>
    int ReadExtents(int descriptor, byte[] request);

    /// <summary>Closes a file.</summary>
    /// <param name="descriptor">The open file.</param>
    void Close(int descriptor);
}
