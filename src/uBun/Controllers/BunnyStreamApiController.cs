using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using uBun.Enums;
using uBun.Services;

namespace uBun.Controllers;

[ApiVersion(Constants.Swagger.Version)]
[ApiExplorerSettings(GroupName = Constants.Swagger.GroupName)]
public class BunnyStreamApiController : BunnyStreamApiControllerBase
{
    private readonly IBunnyStreamService _bunnyStreamService;

    public BunnyStreamApiController(IBunnyStreamService bunnyStreamService) => _bunnyStreamService = bunnyStreamService;

    [HttpGet("status")]
    [ProducesResponseType<VideoStatus>(StatusCodes.Status200OK)]
    public Task<VideoStatus> GetStatus(string videoId) =>
        AssetStatuses.Get(_bunnyStreamService, videoId, HttpContext?.RequestAborted ?? default);

    [HttpGet("sync/{jobId:guid}")]
    public IActionResult GetSync(Guid jobId, [FromServices] SyncStore store)
    {
        var result = store.Result(jobId);
        return result == null ? NoContent() : Ok(new
        {
            assetId = result.VideoId,
            playbackUrl = result.HlsUrl,
            failed = result.Failed
        });
    }
}
