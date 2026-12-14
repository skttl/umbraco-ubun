namespace uBun.Models;

public class BunnyStreamValue
{
    public Guid? JobId { get; set; }
    public string? Sha256 { get; set; }
    public bool Failed { get; set; }
    public string? Src { get; set; }
    public string? VideoId { get; set; }
    public string? HlsUrl { get; set; }
    public string? EmbedUrl { get; set; }
}
