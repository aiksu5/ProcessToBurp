using System.Buffers;
using System.Net.WebSockets;
using System.Text;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Provides independent, authenticated Mihomo WebSocket subscriptions with bounded exponential reconnection.
/// </summary>
public sealed class MihomoWebSocketClient : IMihomoWebSocketClient
{
    private const int MaximumReconnectAttempts = 3;
    private const int ReceiveBufferSize = 16 * 1024;
    private const int MaximumMessageBytes = 1024 * 1024;
    private readonly Uri _controllerBaseUri;
    private readonly string _secret;

    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoWebSocketClient"/> class.
    /// </summary>
    /// <param name="controllerPort">The local Mihomo external-controller port.</param>
    /// <param name="secret">The non-empty per-session Mihomo controller secret.</param>
    public MihomoWebSocketClient(int controllerPort, string secret)
    {
        if (controllerPort is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(controllerPort));
        }

        if (string.IsNullOrWhiteSpace(secret) || secret.Contains('\r') || secret.Contains('\n'))
        {
            throw new ArgumentException("The Mihomo controller secret is invalid.", nameof(secret));
        }

        _controllerBaseUri = new Uri($"ws://127.0.0.1:{controllerPort}/", UriKind.Absolute);
        _secret = secret;
    }

    /// <inheritdoc />
    public async Task ReceiveAsync(
        string relativePathAndQuery,
        Func<string, CancellationToken, Task> onMessageAsync,
        Func<bool> canReconnect,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePathAndQuery);
        ArgumentNullException.ThrowIfNull(onMessageAsync);
        ArgumentNullException.ThrowIfNull(canReconnect);

        var endpoint = BuildEndpoint(relativePathAndQuery);
        var reconnectAttempts = 0;
        Exception? lastException = null;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                using var socket = new ClientWebSocket();
                socket.Options.SetRequestHeader("Authorization", $"Bearer {_secret}");
                await socket.ConnectAsync(endpoint, cancellationToken).ConfigureAwait(false);
                await ReceiveMessagesAsync(socket, onMessageAsync, cancellationToken).ConfigureAwait(false);
                lastException = null;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (WebSocketException exception)
            {
                lastException = exception;
            }
            catch (IOException exception)
            {
                lastException = exception;
            }
            catch (InvalidDataException exception)
            {
                lastException = exception;
            }

            if (!canReconnect())
            {
                return;
            }

            if (reconnectAttempts >= MaximumReconnectAttempts)
            {
                throw new MihomoWebSocketDisconnectedException(endpoint, lastException);
            }

            var delay = TimeSpan.FromMilliseconds(250 * (1 << reconnectAttempts));
            reconnectAttempts++;
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task ReceiveMessagesAsync(
        ClientWebSocket socket,
        Func<string, CancellationToken, Task> onMessageAsync,
        CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(ReceiveBufferSize);

        try
        {
            using var messageBuffer = new MemoryStream();

            while (socket.State == WebSocketState.Open)
            {
                var result = await socket.ReceiveAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    return;
                }

                if (result.MessageType != WebSocketMessageType.Text)
                {
                    throw new InvalidDataException("Mihomo WebSocket returned a non-text message.");
                }

                if (messageBuffer.Length + result.Count > MaximumMessageBytes)
                {
                    throw new InvalidDataException("Mihomo WebSocket message exceeded the 1 MB safety limit.");
                }

                await messageBuffer.WriteAsync(buffer.AsMemory(0, result.Count), cancellationToken).ConfigureAwait(false);
                if (!result.EndOfMessage)
                {
                    continue;
                }

                var message = Encoding.UTF8.GetString(messageBuffer.GetBuffer(), 0, checked((int)messageBuffer.Length));
                messageBuffer.SetLength(0);
                await onMessageAsync(message, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private Uri BuildEndpoint(string relativePathAndQuery)
    {
        if (Uri.TryCreate(relativePathAndQuery, UriKind.Absolute, out _) ||
            relativePathAndQuery.StartsWith("//", StringComparison.Ordinal))
        {
            throw new ArgumentException("Mihomo WebSocket endpoints must be relative to the local controller.", nameof(relativePathAndQuery));
        }

        var endpoint = new Uri(_controllerBaseUri, relativePathAndQuery.TrimStart('/'));
        if (!string.Equals(endpoint.Host, "127.0.0.1", StringComparison.Ordinal) || endpoint.Scheme != "ws")
        {
            throw new InvalidOperationException("Mihomo WebSocket endpoint must remain on local loopback.");
        }

        return endpoint;
    }
}
