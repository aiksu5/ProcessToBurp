using System.Text.Json.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents immutable metadata for the Mihomo executable bundled with a ProcessToBurp release.
/// </summary>
public sealed class MihomoCoreManifest
{
    /// <summary>
    /// Gets or sets the bundled Mihomo release version.
    /// </summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the supported binary architecture identifier.
    /// </summary>
    [JsonPropertyName("architecture")]
    public string Architecture { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the expected executable file name.
    /// </summary>
    [JsonPropertyName("fileName")]
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the SHA-256 hash of the bundled executable, encoded as hexadecimal.
    /// </summary>
    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the license identifier declared for the bundled Mihomo binary.
    /// </summary>
    [JsonPropertyName("license")]
    public string License { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC time at which the binary was selected for packaging.
    /// </summary>
    [JsonPropertyName("bundledAt")]
    public DateTimeOffset BundledAt { get; set; }
}
