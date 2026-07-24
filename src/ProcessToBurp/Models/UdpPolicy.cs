namespace ProcessToBurp.Models;

/// <summary>
/// Specifies how UDP traffic from selected processes is handled.
/// </summary>
public enum UdpPolicy
{
    /// <summary>
    /// Allows UDP traffic to use a direct connection.
    /// </summary>
    Direct,

    /// <summary>
    /// Rejects UDP traffic from selected processes so compatible applications can fall back to TCP.
    /// </summary>
    RejectForSelectedProcesses
}
