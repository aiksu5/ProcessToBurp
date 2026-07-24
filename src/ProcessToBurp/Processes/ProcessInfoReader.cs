using System.ComponentModel;
using System.Diagnostics;
using ProcessToBurp.Models;

namespace ProcessToBurp.Processes;

/// <summary>
/// Safely reads the accessible metadata for a single <see cref="Process"/>.
/// </summary>
public sealed class ProcessInfoReader
{
    /// <summary>
    /// Reads information from a process that may exit or reject metadata access at any point.
    /// </summary>
    /// <param name="process">The process to inspect.</param>
    /// <returns>A process item, or <see langword="null"/> if the process exited before its basic identity was read.</returns>
    public ProcessItem? Read(Process process)
    {
        ArgumentNullException.ThrowIfNull(process);

        int processId;
        string rawProcessName;

        try
        {
            processId = process.Id;
            rawProcessName = process.ProcessName;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (Win32Exception)
        {
            return null;
        }

        var executablePath = TryReadExecutablePath(process);
        var isAccessible = !string.IsNullOrWhiteSpace(executablePath);

        return new ProcessItem
        {
            ProcessId = processId,
            ProcessName = GetProcessName(rawProcessName, executablePath),
            ExecutablePath = executablePath,
            StartTime = TryReadStartTime(process),
            HasMainWindow = TryReadHasMainWindow(process),
            IsAccessible = isAccessible,
            MatchType = isAccessible ? ProcessRuleMatchType.Path : ProcessRuleMatchType.Name
        };
    }

    private static string TryReadExecutablePath(Process process)
    {
        try
        {
            return process.MainModule?.FileName ?? string.Empty;
        }
        catch (InvalidOperationException)
        {
            return string.Empty;
        }
        catch (NotSupportedException)
        {
            return string.Empty;
        }
        catch (Win32Exception)
        {
            return string.Empty;
        }
    }

    private static DateTime? TryReadStartTime(Process process)
    {
        try
        {
            return process.StartTime;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
        catch (Win32Exception)
        {
            return null;
        }
    }

    private static bool TryReadHasMainWindow(Process process)
    {
        try
        {
            return process.MainWindowHandle != IntPtr.Zero;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    private static string GetProcessName(string rawProcessName, string executablePath)
    {
        if (!string.IsNullOrWhiteSpace(executablePath))
        {
            return Path.GetFileName(executablePath);
        }

        if (rawProcessName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            return rawProcessName;
        }

        return $"{rawProcessName}.exe";
    }
}
