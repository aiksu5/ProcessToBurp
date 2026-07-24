using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ProcessToBurp.Core;
using ProcessToBurp.Mihomo.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Reads and validates the fixed Mihomo release bundled with ProcessToBurp.
/// </summary>
public sealed class CoreManifestService : ICoreManifestService
{
    private static readonly Regex Sha256Pattern = new(
        "^[A-Fa-f0-9]{64}$",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
    };

    private readonly AppPaths _appPaths;

    /// <summary>
    /// Initializes a new instance of the <see cref="CoreManifestService"/> class.
    /// </summary>
    /// <param name="appPaths">The installation paths used to locate the bundled core artifacts.</param>
    public CoreManifestService(AppPaths appPaths)
    {
        _appPaths = appPaths ?? throw new ArgumentNullException(nameof(appPaths));
    }

    /// <inheritdoc />
    public async Task<MihomoCoreValidationResult> ValidateAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_appPaths.MihomoManifestPath))
        {
            return Failure("未找到 Mihomo 核心清单。");
        }

        MihomoCoreManifest? manifest;
        try
        {
            await using var manifestStream = new FileStream(
                _appPaths.MihomoManifestPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 16 * 1024,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            manifest = await JsonSerializer.DeserializeAsync<MihomoCoreManifest>(
                manifestStream,
                SerializerOptions,
                cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            return Failure("Mihomo 核心清单不是有效 JSON。");
        }
        catch (IOException)
        {
            return Failure("无法读取 Mihomo 核心清单。");
        }
        catch (UnauthorizedAccessException)
        {
            return Failure("没有读取 Mihomo 核心清单的权限。");
        }

        if (manifest is null)
        {
            return Failure("Mihomo 核心清单为空。");
        }

        var manifestError = ValidateManifest(manifest);
        if (manifestError is not null)
        {
            return Failure(manifestError, manifest);
        }

        if (!File.Exists(_appPaths.MihomoExecutablePath))
        {
            return Failure("未找到内置 mihomo.exe。", manifest);
        }

        if (!File.Exists(_appPaths.MihomoLicensePath))
        {
            return Failure("未找到内置 Mihomo LICENSE 文件。", manifest);
        }

        string actualSha256;
        try
        {
            actualSha256 = await CalculateSha256Async(_appPaths.MihomoExecutablePath, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (IOException)
        {
            return Failure("无法读取内置 mihomo.exe。", manifest);
        }
        catch (UnauthorizedAccessException)
        {
            return Failure("没有读取内置 mihomo.exe 的权限。", manifest);
        }

        if (!string.Equals(manifest.Sha256, actualSha256, StringComparison.OrdinalIgnoreCase))
        {
            return new MihomoCoreValidationResult(
                isValid: false,
                manifest,
                "内置 mihomo.exe 的 SHA-256 与发布清单不匹配。",
                actualSha256);
        }

        return new MihomoCoreValidationResult(
            isValid: true,
            manifest,
            errorMessage: null,
            actualSha256);
    }

    private static async Task<string> CalculateSha256Async(string filePath, CancellationToken cancellationToken)
    {
        await using var executableStream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        var hash = await SHA256.HashDataAsync(executableStream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash);
    }

    private string? ValidateManifest(MihomoCoreManifest manifest)
    {
        if (string.IsNullOrWhiteSpace(manifest.Version))
        {
            return "Mihomo 核心清单缺少版本号。";
        }

        if (!string.Equals(manifest.Architecture, "windows-amd64", StringComparison.OrdinalIgnoreCase))
        {
            return "Mihomo 核心清单的架构不是 windows-amd64。";
        }

        if (!string.Equals(manifest.FileName, "mihomo.exe", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(Path.GetFileName(_appPaths.MihomoExecutablePath), manifest.FileName, StringComparison.OrdinalIgnoreCase))
        {
            return "Mihomo 核心清单中的文件名无效。";
        }

        if (!Sha256Pattern.IsMatch(manifest.Sha256))
        {
            return "Mihomo 核心清单中的 SHA-256 无效。";
        }

        if (string.IsNullOrWhiteSpace(manifest.License))
        {
            return "Mihomo 核心清单缺少许可证信息。";
        }

        if (manifest.BundledAt == default)
        {
            return "Mihomo 核心清单缺少打包时间。";
        }

        return null;
    }

    private static MihomoCoreValidationResult Failure(string message, MihomoCoreManifest? manifest = null)
    {
        return new MihomoCoreValidationResult(
            isValid: false,
            manifest,
            message,
            actualSha256: null);
    }
}
