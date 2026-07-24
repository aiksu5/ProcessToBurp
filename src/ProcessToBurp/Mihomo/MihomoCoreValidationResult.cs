using ProcessToBurp.Mihomo.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Describes whether the bundled Mihomo binary and its manifest passed pre-start validation.
/// </summary>
public sealed class MihomoCoreValidationResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoCoreValidationResult"/> class.
    /// </summary>
    /// <param name="isValid">Whether the bundled core can safely be started.</param>
    /// <param name="manifest">The parsed manifest when it was available.</param>
    /// <param name="errorMessage">A user-safe validation failure reason, when validation failed.</param>
    /// <param name="actualSha256">The calculated executable hash when hashing occurred.</param>
    public MihomoCoreValidationResult(
        bool isValid,
        MihomoCoreManifest? manifest,
        string? errorMessage,
        string? actualSha256)
    {
        IsValid = isValid;
        Manifest = manifest;
        ErrorMessage = errorMessage;
        ActualSha256 = actualSha256;
    }

    /// <summary>
    /// Gets a value indicating whether the binary and manifest passed validation.
    /// </summary>
    public bool IsValid { get; }

    /// <summary>
    /// Gets the parsed manifest when available.
    /// </summary>
    public MihomoCoreManifest? Manifest { get; }

    /// <summary>
    /// Gets a user-safe validation failure message when validation failed.
    /// </summary>
    public string? ErrorMessage { get; }

    /// <summary>
    /// Gets the calculated executable SHA-256 when hashing occurred.
    /// </summary>
    public string? ActualSha256 { get; }
}
