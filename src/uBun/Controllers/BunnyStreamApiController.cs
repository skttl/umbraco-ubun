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
    public async Task<VideoStatus> GetStatus(string videoId)
    {
        var video = await _bunnyStreamService.GetVideo(videoId);
        if (video == null)
        {
            return VideoStatus.NotFound;
        }

        return video.Status switch
        {
            0 or 1 or 2 or 3 => VideoStatus.Preparing,
            4 => VideoStatus.Ready,
            5 or 6 => VideoStatus.Errored,
            _ => VideoStatus.Unknown,
        };
    }
}
