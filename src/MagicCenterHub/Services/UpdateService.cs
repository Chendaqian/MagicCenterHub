using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MagicCenterHub.Services;

/// <summary>
/// 查询最新发布版本，API 不可用时回退到发布页面
/// </summary>
internal static class UpdateService
{
    private const string LatestReleaseApiUrl = "https://api.github.com/repos/ChenDaqian/MagicCenterHub/releases/latest";
    private const string LatestReleaseUrl = "https://github.com/ChenDaqian/MagicCenterHub/releases/latest";
    private static readonly HttpClient UpdateHttpClient = CreateUpdateHttpClient();

    private static HttpClient CreateUpdateHttpClient()
    {
        HttpClient client = new()
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("MagicCenterHub");

        return client;
    }

    internal static async Task<(Version Version, string Url)> GetLatestReleaseAsync()
    {
        try
        {
            return await GetLatestReleaseFromApiAsync();
        }
        catch (Exception apiException)
        {
            try
            {
                return await GetLatestReleaseFromPageAsync();
            }
            catch (Exception pageException)
            {
                throw new InvalidOperationException(
                    $"GitHub API 和 Release 页面均无法访问：{pageException.Message}", apiException);
            }
        }
    }

    private static async Task<(Version Version, string Url)> GetLatestReleaseFromApiAsync()
    {
        using HttpResponseMessage response = await UpdateHttpClient.GetAsync(LatestReleaseApiUrl);
        response.EnsureSuccessStatusCode();

        await using Stream responseStream = await response.Content.ReadAsStreamAsync();
        using JsonDocument document = await JsonDocument.ParseAsync(responseStream);
        JsonElement root = document.RootElement;

        if (!root.TryGetProperty("tag_name", out JsonElement tagElement) ||
            !TryParseReleaseVersion(tagElement.GetString(), out Version latestVersion))
        {
            throw new InvalidOperationException("GitHub Release 版本无效。");
        }

        string releaseUrl = LatestReleaseUrl;
        if (root.TryGetProperty("html_url", out JsonElement urlElement) &&
            Uri.TryCreate(urlElement.GetString(), UriKind.Absolute, out Uri? parsedUrl) &&
            parsedUrl.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase))
        {
            releaseUrl = parsedUrl.AbsoluteUri;
        }

        return (latestVersion, releaseUrl);
    }

    private static async Task<(Version Version, string Url)> GetLatestReleaseFromPageAsync()
    {
        using HttpResponseMessage response = await UpdateHttpClient.GetAsync(
            LatestReleaseUrl, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        Uri? finalUri = response.RequestMessage?.RequestUri;
        string? tagName = finalUri?.Segments.LastOrDefault()?.Trim('/');
        string releaseUrl = finalUri?.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) == true
            ? finalUri.AbsoluteUri
            : LatestReleaseUrl;

        string pageContent = await response.Content.ReadAsStringAsync();
        if (!TryParseReleaseVersion(tagName, out Version latestVersion))
        {
            Match tagMatch = Regex.Match(
                pageContent,
                @"/ChenDaqian/MagicCenterHub/releases/tag/([^""/?<]+)",
                RegexOptions.IgnoreCase);
            tagName = tagMatch.Success ? tagMatch.Groups[1].Value : null;
            releaseUrl = tagName == null
                ? releaseUrl
                : $"https://github.com/ChenDaqian/MagicCenterHub/releases/tag/{tagName}";
        }

        if (!TryParseReleaseVersion(tagName, out latestVersion))
            throw new InvalidOperationException("无法从 GitHub Release 页面读取版本。");

        return (latestVersion, releaseUrl);
    }

    private static bool TryParseReleaseVersion(string? tagName, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(tagName))
            return false;

        string normalized = tagName.Trim().TrimStart('v', 'V');
        int suffixIndex = normalized.IndexOfAny(['-', '+']);
        if (suffixIndex >= 0)
            normalized = normalized[..suffixIndex];

        if (!Version.TryParse(normalized, out Version? parsedVersion) || parsedVersion == null)
            return false;

        version = parsedVersion;

        return true;
    }
}