using System.Drawing;

namespace ProcessToBurp.Processes;

/// <summary>
/// Retrieves executable icons with a reliable application-icon fallback.
/// </summary>
public sealed class ProcessIconProvider
{
    /// <summary>
    /// Gets an icon for an executable path.
    /// </summary>
    /// <param name="executablePath">The executable path to inspect.</param>
    /// <returns>An icon owned by the caller, which should dispose it after use.</returns>
    public Icon GetIcon(string? executablePath)
    {
        if (!string.IsNullOrWhiteSpace(executablePath))
        {
            try
            {
                var extractedIcon = Icon.ExtractAssociatedIcon(executablePath);
                if (extractedIcon is not null)
                {
                    return extractedIcon;
                }
            }
            catch (ArgumentException)
            {
            }
            catch (FileNotFoundException)
            {
            }
            catch (System.ComponentModel.Win32Exception)
            {
            }
        }

        return (Icon)SystemIcons.Application.Clone();
    }
}
