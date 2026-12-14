using Microsoft.Extensions.Caching.Memory;
using uBun.Enums;

namespace uBun.Services;

internal static class AssetStatuses
{
    private static readonly MemoryCache Cache = new(new MemoryCacheOptions { SizeLimit = 4096 });
    private static readonly SemaphoreSlim[] Gates = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    private static SemaphoreSlim Gate(string id) => Gates[(uint)id.GetHashCode() % Gates.Length];

    internal static async Task Invalidate(string id)
    {
        var gate = Gate(id);
        await gate.WaitAsync();
        try { Cache.Remove(id); }
        finally { gate.Release(); }
    }

    internal static async Task<VideoStatus> Get(IBunnyStreamService service, string id, CancellationToken token)
    {
        if (Cache.TryGetValue(id, out VideoStatus status)) return status;
        var gate = Gate(id);
        await gate.WaitAsync(token);
        try
        {
            if (Cache.TryGetValue(id, out status)) return status;
            var asset = await service.GetVideo(id, token);
            if (asset == null) return VideoStatus.NotFound;
            status = asset.Status switch
            {
                0 or 1 or 2 or 3 => VideoStatus.Preparing,
                4 => VideoStatus.Ready,
                5 or 6 => VideoStatus.Errored,
                _ => VideoStatus.Unknown,
            };
            var seconds = status switch { VideoStatus.Ready => 600, VideoStatus.Errored => 30, _ => 4 };
            return Cache.Set(id, status, new MemoryCacheEntryOptions().SetSize(1)
                .SetAbsoluteExpiration(TimeSpan.FromSeconds(seconds)));
        }
        finally { gate.Release(); }
    }
}
