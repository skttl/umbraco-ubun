using System.Text.Json;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;
using uBun.Models;
using uBun.Services;

namespace uBun.NotificationHandlers;

public abstract class NotificationHandlerBase
{
    private readonly ILogger<NotificationHandlerBase> _logger;
    private readonly IDataTypeService _dataTypeService;
    private readonly IBunnyStreamService _bunnyStreamService;
    private readonly MediaFileManager _mediaFileManager;

    public NotificationHandlerBase(
        ILogger<NotificationHandlerBase> logger,
        IDataTypeService dataTypeService,
        IBunnyStreamService bunnyStreamService,
        MediaFileManager mediaFileManager)
    {
        _logger = logger;
        _dataTypeService = dataTypeService;
        _bunnyStreamService = bunnyStreamService;
        _mediaFileManager = mediaFileManager;
    }

    public async Task<bool> TryDeleteSyncedUploadFilesFromBunnyStream(IContentBase node)
    {
        try
        {
            return await DeleteSyncedUploadFilesFromBunnyStream(node);
        }
        catch
        {
            _logger.LogError(
                "An error occurred while deleting synced upload files from Bunny Stream for content with ID {ContentId}",
                node.Id
            );
            return false;
        }
    }

    public async Task<bool> TrySyncUploadFilesToBunnyStream(IContentBase node)
    {
        try
        {
            return await SyncUploadFilesToBunnyStream(node);
        }
        catch
        {
            _logger.LogError(
                "An error occurred while syncing upload files to Bunny Stream for content with ID {ContentId}",
                node.Id
            );
            return false;
        }
    }

    /// <summary>
    /// Syncs upload files to Bunny Stream when the content has Bunny Stream sync properties.
    /// </summary>
    /// <param name="node"></param>
    /// <returns>boolean indicating if any changes were made</returns>
    public async Task<bool> SyncUploadFilesToBunnyStream(IContentBase node)
    {
        var isUpdated = false;

        var bunnySyncProperties = node.Properties.Where(x =>
            x.PropertyType.PropertyEditorAlias == Constants.PropertyEditorSchema
        );

        foreach (var bunnySyncProperty in bunnySyncProperties)
        {
            var dataType = await _dataTypeService.GetAsync(
                bunnySyncProperty.PropertyType.DataTypeKey
            );

            if (
                dataType is null
                || dataType.ConfigurationData.TryGetValue(
                    Constants.UploadPropertyAlias,
                    out var value
                )
                    is false
                || value is not string uploadPropertyAlias
                || string.IsNullOrWhiteSpace(uploadPropertyAlias)
            )
            {
                continue;
            }

            var existingStringValue = node.GetValue<string>(bunnySyncProperty.Alias);

            var existingValue =
                existingStringValue.IsNullOrWhiteSpace() is false
                && existingStringValue.StartsWith("{")
                    ? JsonSerializer.Deserialize<BunnyStreamValue>(existingStringValue)
                    : null;

            var canContinue =
                node.IsPropertyDirty(uploadPropertyAlias)
                || existingValue?.Src != node.GetValue<string>(uploadPropertyAlias);

            if (canContinue == false)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(existingValue?.VideoId) is false)
            {
                await _bunnyStreamService.DeleteVideo(existingValue.VideoId);
                node.SetValue(bunnySyncProperty.Alias, null);
                isUpdated = true;
            }

            using (MemoryStream ms = new MemoryStream())
            {
                var fileStream = _mediaFileManager.GetFile(node, out var _, uploadPropertyAlias);
                fileStream.CopyTo(ms);
                var byteArray = ms.ToArray();

                if (byteArray is not null && byteArray.Length > 0)
                {
                    var video = await _bunnyStreamService.CreateVideo(byteArray, node.Name ?? "Untitled video");

                    node.SetValue(
                        bunnySyncProperty.Alias,
                        JsonSerializer.Serialize(
                            new BunnyStreamValue()
                            {
                                VideoId = video.Guid,
                                HlsUrl = video.HlsUrl,
                                EmbedUrl = video.EmbedUrl,
                                Src = node.GetValue<string>(uploadPropertyAlias),
                            }
                        )
                    );

                    isUpdated = true;
                }
            }
        }

        return isUpdated;
    }

    /// <summary>
    /// Deletes the files from Bunny Stream if the content has Bunny Stream sync properties.
    /// </summary>
    /// <param name="node"></param>
    /// <returns>boolean indicating if any changes were made</returns>
    public async Task<bool> DeleteSyncedUploadFilesFromBunnyStream(IContentBase node)
    {
        var isUpdated = false;

        var bunnySyncProperties = node.Properties.Where(x =>
            x.PropertyType.PropertyEditorAlias == Constants.PropertyEditorSchema
        );

        foreach (var bunnySyncProperty in bunnySyncProperties)
        {
            var dataType = await _dataTypeService.GetAsync(
                bunnySyncProperty.PropertyType.DataTypeKey
            );

            var existingStringValue = node.GetValue<string>(bunnySyncProperty.Alias);

            var existingValue =
                existingStringValue.IsNullOrWhiteSpace() is false
                && existingStringValue.StartsWith("{")
                    ? JsonSerializer.Deserialize<BunnyStreamValue>(existingStringValue)
                    : null;

            if (existingValue is null || existingValue.VideoId.IsNullOrWhiteSpace())
            {
                continue;
            }

            await _bunnyStreamService.DeleteVideo(existingValue.VideoId);
            node.SetValue(bunnySyncProperty.Alias, null);
            isUpdated = true;
        }

        return isUpdated;
    }

    public static bool ResetBunnyStreamValuesWithoutDeleting(IContentBase node)
    {
        var isUpdated = false;

        var bunnySyncProperties = node.Properties.Where(x =>
            x.PropertyType.PropertyEditorAlias == Constants.PropertyEditorSchema
        );

        foreach (var bunnySyncProperty in bunnySyncProperties)
        {
            node.SetValue(bunnySyncProperty.Alias, null);
            isUpdated = isUpdated || node.IsPropertyDirty(bunnySyncProperty.Alias);
        }

        return isUpdated;
    }
}
