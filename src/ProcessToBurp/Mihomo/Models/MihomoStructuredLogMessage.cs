using System.Text.Json.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents the safe structured fields emitted by Mihomo's logs WebSocket endpoint.
/// </summary>
public sealed class MihomoStructuredLogMessage
{
    /// <summary>
    /// Gets or sets the log time in Mihomo's <c>HH:mm:ss</c> representation.
    /// </summary>
    [JsonPropertyName("time")]
    public string Time { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Mihomo log level.
    /// </summary>
    [JsonPropertyName("level")]
    public string Level { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the log message text.
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}
