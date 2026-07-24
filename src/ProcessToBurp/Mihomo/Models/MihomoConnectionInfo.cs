using System.Text.Json.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents one active Mihomo connection from the connections API snapshot.
/// </summary>
public sealed class MihomoConnectionInfo
{
    /// <summary>
    /// Gets or sets the unique Mihomo connection identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the connection metadata.
    /// </summary>
    [JsonPropertyName("metadata")]
    public MihomoConnectionMetadata? Metadata { get; set; } = new();

    /// <summary>
    /// Gets or sets bytes uploaded on this connection.
    /// </summary>
    [JsonPropertyName("upload")]
    public long Upload { get; set; }

    /// <summary>
    /// Gets or sets bytes downloaded on this connection.
    /// </summary>
    [JsonPropertyName("download")]
    public long Download { get; set; }

    /// <summary>
    /// Gets or sets the connection start time.
    /// </summary>
    [JsonPropertyName("start")]
    public DateTimeOffset Start { get; set; }

    /// <summary>
    /// Gets or sets the proxy chain selected by Mihomo.
    /// </summary>
    [JsonPropertyName("chains")]
    public List<string>? Chains { get; set; } = [];

    /// <summary>
    /// Gets or sets the provider proxy chain selected by Mihomo.
    /// </summary>
    [JsonPropertyName("providerChains")]
    public List<string>? ProviderChains { get; set; } = [];

    /// <summary>
    /// Gets or sets the matched Mihomo rule type.
    /// </summary>
    [JsonPropertyName("rule")]
    public string Rule { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the matched Mihomo rule payload.
    /// </summary>
    [JsonPropertyName("rulePayload")]
    public string RulePayload { get; set; } = string.Empty;
}
