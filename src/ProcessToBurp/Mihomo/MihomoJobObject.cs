using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using ProcessToBurp.Native;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Owns a Windows Job Object that terminates assigned Mihomo processes when the application exits unexpectedly.
/// </summary>
public sealed class MihomoJobObject : IDisposable
{
    private readonly SafeFileHandle _jobHandle;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoJobObject"/> class with KILL_ON_JOB_CLOSE enabled.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">Thrown when the current operating system is not Windows.</exception>
    /// <exception cref="Win32Exception">Thrown when Windows cannot create or configure the job object.</exception>
    public MihomoJobObject()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows Job Objects are only available on Windows.");
        }

        _jobHandle = JobObjectNative.CreateJobObject(IntPtr.Zero, name: null);
        if (_jobHandle.IsInvalid)
        {
            _jobHandle.Dispose();
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to create the Mihomo Job Object.");
        }

        try
        {
            ConfigureKillOnClose();
        }
        catch
        {
            _jobHandle.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Adds a running Mihomo process to the job object.
    /// </summary>
    /// <param name="process">The child process launched by ProcessToBurp.</param>
    /// <exception cref="ObjectDisposedException">Thrown when the job object was already released.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the process has already exited.</exception>
    /// <exception cref="Win32Exception">Thrown when Windows cannot assign the process to this job.</exception>
    public void Assign(Process process)
    {
        ArgumentNullException.ThrowIfNull(process);
        ThrowIfDisposed();

        if (process.HasExited)
        {
            throw new InvalidOperationException("The Mihomo process exited before it could be assigned to a Job Object.");
        }

        if (!JobObjectNative.AssignProcessToJobObject(_jobHandle, process.SafeHandle))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to assign the Mihomo process to the Job Object.");
        }
    }

    /// <summary>
    /// Releases the job handle. Windows terminates all still-assigned child processes because KILL_ON_JOB_CLOSE is set.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _jobHandle.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private void ConfigureKillOnClose()
    {
        var limits = new JobObjectNative.JobObjectExtendedLimitInformation
        {
            BasicLimitInformation = new JobObjectNative.JobObjectBasicLimitInformation
            {
                LimitFlags = JobObjectNative.JobObjectLimitKillOnJobClose
            }
        };
        var informationLength = Marshal.SizeOf<JobObjectNative.JobObjectExtendedLimitInformation>();
        var informationPointer = Marshal.AllocHGlobal(informationLength);

        try
        {
            Marshal.StructureToPtr(limits, informationPointer, fDeleteOld: false);
            if (!JobObjectNative.SetInformationJobObject(
                _jobHandle,
                JobObjectNative.JobObjectInfoClassExtendedLimitInformation,
                informationPointer,
                (uint)informationLength))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to configure KILL_ON_JOB_CLOSE for Mihomo.");
            }
        }
        finally
        {
            Marshal.DestroyStructure<JobObjectNative.JobObjectExtendedLimitInformation>(informationPointer);
            Marshal.FreeHGlobal(informationPointer);
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
