namespace uBun.Configuration;

public class BunnyStreamSettings
{
    public string ApiBasePath { get; set; } = "https://video.bunnycdn.com";
    public long LibraryId { get; set; }
    public string? ApiKey { get; set; }
    public string? PullZoneHostname { get; set; }
}
