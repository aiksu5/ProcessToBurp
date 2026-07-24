namespace ProcessToBurp.Mihomo;

/// <summary>
/// Validates the Mihomo binary bundled with ProcessToBurp before the core is launched.
/// </summary>
public interface ICoreManifestService
{
    /// <summary>
    /// Validates the core manifest, executable hash, architecture, and bundled license file.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels manifest reading or hashing.</param>
    /// <returns>A validation result that is safe to display in the user interface.</returns>
    Task<MihomoCoreValidationResult> ValidateAsync(CancellationToken cancellationToken);
}
