using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using uBun.Configuration;

namespace uBun.Services;

public sealed class BunnyStreamService : IBunnyStreamService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptionsMonitor<BunnyStreamSettings> _options;

    public BunnyStreamService(IHttpClientFactory httpClientFactory, IOptionsMonitor<BunnyStreamSettings> options)
    {
        _httpClientFactory = httpClientFactory;
        _options = options;
    }

    public async Task<BunnyVideo> CreateVideo(byte[] bytes, string title, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        return await Upload(stream, bytes.Length, title, cancellationToken);
    }

    internal async Task<BunnyVideo> Upload(Stream stream, long length, string title, CancellationToken cancellationToken)
    {
        var settings = GetSettings();
        using var client = CreateClient(settings);
        using var createResponse = await client.PostAsJsonAsync($"library/{settings.LibraryId}/videos", new CreateVideoRequest(title), cancellationToken);
        await createResponse.EnsureSuccessStatusCodeAsync();

        var video = await createResponse.Content.ReadFromJsonAsync<BunnyVideo>(cancellationToken);
        ArgumentNullException.ThrowIfNull(video);

        using var content = new StreamContent(stream);
        content.Headers.ContentLength = length;
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var uploadResponse = await client.PutAsync($"library/{settings.LibraryId}/videos/{video.Guid}", content, cancellationToken);
        await uploadResponse.EnsureSuccessStatusCodeAsync();
        return AddPlaybackUrls(video, settings);
    }

    public async Task<BunnyVideo?> GetVideo(string videoId, CancellationToken cancellationToken = default)
    {
        var settings = GetSettings();
        using var response = await CreateClient(settings).GetAsync($"library/{settings.LibraryId}/videos/{videoId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await response.EnsureSuccessStatusCodeAsync();
        var video = await response.Content.ReadFromJsonAsync<BunnyVideo>(cancellationToken);
        return video is null ? null : AddPlaybackUrls(video, settings);
    }

    public async Task DeleteVideo(string videoId, CancellationToken cancellationToken = default)
    {
        var settings = GetSettings();
        using var response = await CreateClient(settings).DeleteAsync($"library/{settings.LibraryId}/videos/{videoId}", cancellationToken);
        if (response.StatusCode != System.Net.HttpStatusCode.NotFound)
        {
            await response.EnsureSuccessStatusCodeAsync();
        }
        await AssetStatuses.Invalidate(videoId);
    }

    private BunnyStreamSettings GetSettings()
    {
        var settings = _options.CurrentValue;
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.ApiBasePath);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.LibraryId);
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.ApiKey);
        return settings;
    }

    private HttpClient CreateClient(BunnyStreamSettings settings)
    {
        var client = _httpClientFactory.CreateClient(nameof(BunnyStreamService));
        client.Timeout = TimeSpan.FromMinutes(30);
        client.BaseAddress = new Uri(settings.ApiBasePath.TrimEnd('/') + "/");
        client.DefaultRequestHeaders.Add("AccessKey", settings.ApiKey);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    private static BunnyVideo AddPlaybackUrls(BunnyVideo video, BunnyStreamSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.PullZoneHostname))
        {
            var host = settings.PullZoneHostname.TrimEnd('/');
            video.HlsUrl = $"https://{host}/{video.Guid}/playlist.m3u8";
            video.EmbedUrl = $"https://player.mediadelivery.net/embed/{settings.LibraryId}/{video.Guid}";
        }

        return video;
    }

    private sealed record CreateVideoRequest(string title);
}

public sealed class BunnyVideo
{
    [JsonPropertyName("guid")] public string Guid { get; init; } = string.Empty;
    [JsonPropertyName("status")] public int Status { get; init; }
    [JsonPropertyName("encodeProgress")] public int EncodeProgress { get; init; }
    [JsonIgnore] public string? HlsUrl { get; set; }
    [JsonIgnore] public string? EmbedUrl { get; set; }
}

internal static class HttpResponseMessageExtensions
{
    public static async Task EnsureSuccessStatusCodeAsync(this HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        var detail = await response.Content.ReadAsStringAsync();
        throw new HttpRequestException($"Bunny Stream returned {(int)response.StatusCode} ({response.ReasonPhrase}): {detail}");
    }
}
