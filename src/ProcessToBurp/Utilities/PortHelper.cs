using System.Net;
using System.Net.Sockets;

namespace ProcessToBurp.Utilities;

/// <summary>
/// Provides short-lived loopback port availability checks for Mihomo's local controller.
/// </summary>
public static class PortHelper
{
    /// <summary>
    /// Reserves an ephemeral loopback socket long enough to obtain an available TCP port number.
    /// </summary>
    /// <returns>A currently available loopback port. The caller must still handle the unavoidable bind race.</returns>
    public static int GetAvailableLoopbackPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, port: 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    /// <summary>
    /// Checks whether a specified loopback TCP port can currently be bound.
    /// </summary>
    /// <param name="port">The requested TCP port.</param>
    /// <returns><see langword="true"/> when the port is currently available.</returns>
    public static bool IsLoopbackPortAvailable(int port)
    {
        if (port is < 1 or > 65535)
        {
            return false;
        }

        try
        {
            using var listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }
}
