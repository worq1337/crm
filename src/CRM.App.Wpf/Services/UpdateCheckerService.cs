using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;

namespace CRM.App.Wpf.Services;

public class UpdateInfo
{
    public string Version { get; set; } = string.Empty;
    public string? ReleaseNotes { get; set; }
    public string? DownloadUrl { get; set; }
    public string? AssetName { get; set; }
}

/// <summary>
/// Проверка обновлений через GitHub Releases + скачивание установщика.
/// </summary>
public class UpdateCheckerService
{
    private readonly HttpClient _httpClient;
    private readonly string _owner = "worq1337";
    private readonly string _repo = "crm";
    private readonly Version _currentVersion;
    private readonly string? _expectedShaBase64 = "8rQjFb1apMSauIoW9VjWwf7PsVMck8VKVV90DHvu8s4";

    public UpdateCheckerService(string? currentVersionOverride = null)
    {
        var versionString = currentVersionOverride ??
                            System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString() ??
                            "0.1.0";
        _currentVersion = Version.TryParse(versionString, out var parsed) ? parsed : new Version(0, 1, 0);

        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        _httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("CRM.Warehouse", _currentVersion.ToString()));
    }

    public async Task<UpdateInfo?> CheckForUpdatesAsync()
    {
        var url = $"https://api.github.com/repos/{_owner}/{_repo}/releases/latest";
        var response = await _httpClient.GetAsync(url);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);
        var root = doc.RootElement;
        var tag = root.TryGetProperty("tag_name", out var tagElement)
            ? tagElement.GetString() ?? string.Empty
            : string.Empty;

        var latestVersion = ParseVersion(tag);
        if (latestVersion <= _currentVersion)
        {
            return null;
        }

        var asset = root.TryGetProperty("assets", out var assetsElement)
            ? assetsElement.EnumerateArray().FirstOrDefault()
            : default;

        return new UpdateInfo
        {
            Version = tag,
            ReleaseNotes = root.TryGetProperty("body", out var bodyElement) ? bodyElement.GetString() : null,
            DownloadUrl = asset.ValueKind == JsonValueKind.Undefined
                ? null
                : asset.GetProperty("browser_download_url").GetString(),
            AssetName = asset.ValueKind == JsonValueKind.Undefined
                ? null
                : asset.GetProperty("name").GetString()
        };
    }

    public async Task<string?> DownloadUpdateAsync(UpdateInfo info, string destinationDirectory)
    {
        if (string.IsNullOrWhiteSpace(info.DownloadUrl))
        {
            return null;
        }

        Directory.CreateDirectory(destinationDirectory);
        var fileName = info.AssetName ?? $"CRM-Warehouse-{info.Version}.exe";
        var targetPath = Path.Combine(destinationDirectory, fileName);

        using var response = await _httpClient.GetAsync(info.DownloadUrl);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using (var fileStream = File.Create(targetPath))
        {
            await response.Content.CopyToAsync(fileStream);
        }

        if (!string.IsNullOrWhiteSpace(_expectedShaBase64))
        {
            var isValid = await ValidateSha256Async(targetPath, _expectedShaBase64);
            if (!isValid)
            {
                File.Delete(targetPath);
                throw new InvalidOperationException("Контрольная сумма скачанного файла не совпадает с ожидаемой.");
            }
        }

        return targetPath;
    }

    private static Version ParseVersion(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
        {
            return new Version(0, 0, 0);
        }

        var cleaned = tag.TrimStart('v', 'V');
        return Version.TryParse(cleaned, out var version)
            ? version
            : new Version(0, 0, 0);
    }

    private static async Task<bool> ValidateSha256Async(string filePath, string expectedBase64)
    {
        await using var stream = File.OpenRead(filePath);
        using var sha = SHA256.Create();
        var hash = await sha.ComputeHashAsync(stream);
        var actual = Convert.ToBase64String(hash);
        return string.Equals(actual, expectedBase64, StringComparison.Ordinal);
    }
}
