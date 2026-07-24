using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProcessToBurp.Core;
using ProcessToBurp.Mihomo.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Provides long-lived, loopback-only REST access to a running Mihomo controller.
/// </summary>
public sealed class MihomoApiClient : IMihomoApiClient, IDisposable
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
    };

    private readonly AppPaths _appPaths;
    private readonly HttpClient _httpClient;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoApiClient"/> class.
    /// </summary>
    /// <param name="appPaths">The runtime directory allowed for Mihomo configuration reloads.</param>
    /// <param name="controllerPort">The local Mihomo external-controller port.</param>
    /// <param name="secret">The non-empty per-session Mihomo controller secret.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the controller port is outside the TCP port range.</exception>
    /// <exception cref="ArgumentException">Thrown when the secret is empty.</exception>
    public MihomoApiClient(AppPaths appPaths, int controllerPort, string secret)
    {
        _appPaths = appPaths ?? throw new ArgumentNullException(nameof(appPaths));

        if (controllerPort is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(controllerPort));
        }

        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new ArgumentException("The Mihomo controller secret must not be empty.", nameof(secret));
        }

        _httpClient = new HttpClient
        {
            BaseAddress = new Uri($"http://127.0.0.1:{controllerPort}/", UriKind.Absolute),
            Timeout = TimeSpan.FromSeconds(10)
        };
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret);
    }

    /// <inheritdoc />
    public async Task<MihomoVersionInfo> GetVersionAsync(CancellationToken cancellationToken)
    {
        var document = await GetJsonAsync("version", cancellationToken).ConfigureAwait(false);
        var version = document.Deserialize<MihomoVersionInfo>(SerializerOptions);
        return version ?? throw new JsonException("The Mihomo version response was empty.");
    }

    /// <inheritdoc />
    public async Task<MihomoConfigsInfo> GetConfigsAsync(CancellationToken cancellationToken)
    {
        var document = await GetJsonAsync("configs", cancellationToken).ConfigureAwait(false);
        var configs = document.Deserialize<MihomoConfigsInfo>(SerializerOptions);
        return configs ?? throw new JsonException("The Mihomo configs response was empty.");
    }

    /// <inheritdoc />
    public async Task ReloadConfigAsync(string configurationPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configurationPath);
        ThrowIfDisposed();

        var fullConfigurationPath = EnsureRuntimeConfigurationPath(configurationPath);
        var payload = JsonSerializer.Serialize(new MihomoConfigReloadRequest
        {
            Path = fullConfigurationPath,
            Payload = string.Empty
        }, SerializerOptions);

        using var request = new HttpRequestMessage(HttpMethod.Put, "configs?force=true")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        EnsureSuccess(response);
    }

    /// <inheritdoc />
    public Task<JsonElement> GetRulesAsync(CancellationToken cancellationToken)
    {
        return GetJsonAsync("rules", cancellationToken);
    }

    /// <inheritdoc />
    public Task<JsonElement> GetConnectionsAsync(CancellationToken cancellationToken)
    {
        return GetJsonAsync("connections", cancellationToken);
    }

    /// <inheritdoc />
    public Task CloseAllConnectionsAsync(CancellationToken cancellationToken)
    {
        return DeleteAsync("connections", cancellationToken);
    }

    /// <inheritdoc />
    public Task CloseConnectionAsync(string connectionId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);
        return DeleteAsync($"connections/{Uri.EscapeDataString(connectionId)}", cancellationToken);
    }

    /// <summary>
    /// Releases the long-lived HTTP client and clears the in-memory authorization header with it.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _httpClient.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private async Task<JsonElement> GetJsonAsync(string relativePath, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();

        using var response = await _httpClient.GetAsync(
            relativePath,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);
        EnsureSuccess(response);

        await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var document = await JsonDocument.ParseAsync(contentStream, cancellationToken: cancellationToken).ConfigureAwait(false);
        return document.RootElement.Clone();
    }

    private async Task DeleteAsync(string relativePath, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();

        using var response = await _httpClient.DeleteAsync(relativePath, cancellationToken).ConfigureAwait(false);
        EnsureSuccess(response);
    }

    private string EnsureRuntimeConfigurationPath(string configurationPath)
    {
        var fullRuntimeDirectory = Path.GetFullPath(_appPaths.RuntimeDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var fullConfigurationPath = Path.GetFullPath(configurationPath);

        if (!fullConfigurationPath.StartsWith(fullRuntimeDirectory, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Mihomo can only reload configuration files in the ProcessToBurp runtime directory.");
        }

        return fullConfigurationPath;
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Mihomo API returned HTTP {(int)response.StatusCode}.");
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    private sealed class MihomoConfigReloadRequest
    {
        [JsonPropertyName("path")]
        public string Path { get; init; } = string.Empty;

        [JsonPropertyName("payload")]
        public string Payload { get; init; } = string.Empty;
    }
}
