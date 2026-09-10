namespace uBun.Services;

public interface IBunnyStreamService
{
    public Task<BunnyVideo> CreateVideo(
        byte[] bytes,
        string title,
        CancellationToken cancellationToken = default
    );
    public Task<BunnyVideo?> GetVideo(
        string videoId,
        CancellationToken cancellationToken = default
    );
    public Task DeleteVideo(string videoId, CancellationToken cancellationToken = default);
}
