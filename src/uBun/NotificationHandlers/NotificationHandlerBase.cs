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
    protected SyncStore? Store { get; init; }
    private readonly Dictionary<Guid, string?> _aliases = [];

    protected async Task ProcessBatch(IEnumerable<IContentBase> nodes,
        Func<IContentBase, Task<bool>> process, CancellationToken token)
    {
        _aliases.Clear();
        foreach (var node in nodes)
        {
            token.ThrowIfCancellationRequested();
            await process(node);
        }
    }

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
                "An error occurred while deleting synced upload files from BunnyStream for content with ID {ContentId}",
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
                "An error occurred while syncing upload files to BunnyStream for content with ID {ContentId}",
                node.Id
            );
            return false;
        }
    }

    /// <summary>
    /// Syncs upload files to BunnyStream when the content has uBun sync properties.
    /// </summary>
    /// <param name="node"></param>
    /// <returns>boolean indicating if any changes were made</returns>
    public async Task<bool> SyncUploadFilesToBunnyStream(IContentBase node)
    {
        var isUpdated = false;

        var bunnyStreamSyncProperties = node.Properties.Where(x =>
            x.PropertyType.PropertyEditorAlias == Constants.PropertyEditorSchema
        );

        foreach (var bunnyStreamSyncProperty in bunnyStreamSyncProperties)
        {
            var key = bunnyStreamSyncProperty.PropertyType.DataTypeKey;
            if (!_aliases.TryGetValue(key, out var uploadPropertyAlias))
            {
                var dataType = await _dataTypeService.GetAsync(key);
                uploadPropertyAlias = dataType?.ConfigurationData.TryGetValue(Constants.UploadPropertyAlias, out var alias) == true
                    ? alias as string : null;
                _aliases[key] = uploadPropertyAlias;
            }
            if (string.IsNullOrWhiteSpace(uploadPropertyAlias)) continue;

            var existingStringValue = node.GetValue<string>(bunnyStreamSyncProperty.Alias);

            var existingValue =
                existingStringValue.IsNullOrWhiteSpace() is false
                && existingStringValue.StartsWith("{")
                    ? JsonSerializer.Deserialize<BunnyStreamValue>(existingStringValue)
                    : null;

            var src = node.GetValue<string>(uploadPropertyAlias);
            if (!node.IsPropertyDirty(uploadPropertyAlias) && existingValue?.Src == src
                && !(existingValue?.JobId is Guid job && Store?.Result(job)?.Failed == true))
                continue;

            BunnyStreamValue? next = null;
            if (Store != null)
            {
                next = Store.Schedule(node, bunnyStreamSyncProperty.Alias, uploadPropertyAlias, src, existingValue);
            }
            else
            {
                // Preserve direct invocation through the original handler constructors.
                if (!string.IsNullOrWhiteSpace(src))
                {
                    var (asset, hash) = await SyncWorker.Upload(_mediaFileManager, _bunnyStreamService, node,
                        uploadPropertyAlias, existingValue ?? new BunnyStreamValue(), default);
                    if (asset == null) continue;
                    if (asset.HlsUrl == null)
                        asset = await _bunnyStreamService.GetVideo(asset.Guid!) ?? throw new InvalidOperationException();
                    next = new BunnyStreamValue { Src = src, VideoId = asset.Guid,
                        HlsUrl = asset.HlsUrl, EmbedUrl = asset.EmbedUrl, Sha256 = hash };
                }
                if (!string.IsNullOrWhiteSpace(existingValue?.VideoId))
                    await _bunnyStreamService.DeleteVideo(existingValue.VideoId);
            }
            node.SetValue(bunnyStreamSyncProperty.Alias, next == null ? null : JsonSerializer.Serialize(next));
            isUpdated = true;
        }

        return isUpdated;
    }

    /// <summary>
    /// Deletes the files from BunnyStream if the content has any uBun sync properties.
    /// </summary>
    /// <param name="node"></param>
    /// <returns>boolean indicating if any changes were made</returns>
    public async Task<bool> DeleteSyncedUploadFilesFromBunnyStream(IContentBase node)
    {
        var isUpdated = false;

        var bunnyStreamSyncProperties = node.Properties.Where(x =>
            x.PropertyType.PropertyEditorAlias == Constants.PropertyEditorSchema
        );

        foreach (var bunnyStreamSyncProperty in bunnyStreamSyncProperties)
        {
            var existingStringValue = node.GetValue<string>(bunnyStreamSyncProperty.Alias);

            var existingValue =
                existingStringValue.IsNullOrWhiteSpace() is false
                && existingStringValue.StartsWith("{")
                    ? JsonSerializer.Deserialize<BunnyStreamValue>(existingStringValue)
                    : null;

            if (existingValue is null || (existingValue.JobId == null && existingValue.VideoId.IsNullOrWhiteSpace()))
            {
                continue;
            }

            if (Store != null) Store.Schedule(node, bunnyStreamSyncProperty.Alias, "", null, existingValue);
            else if (existingValue.VideoId != null) await _bunnyStreamService.DeleteVideo(existingValue.VideoId);
            node.SetValue(bunnyStreamSyncProperty.Alias, null);
            isUpdated = true;
        }

        return isUpdated;
    }

    public static bool ResetBunnyStreamValuesWithoutDeleting(IContentBase node)
    {
        var isUpdated = false;

        var bunnyStreamSyncProperties = node.Properties.Where(x =>
            x.PropertyType.PropertyEditorAlias == Constants.PropertyEditorSchema
        );

        foreach (var bunnyStreamSyncProperty in bunnyStreamSyncProperties)
        {
            node.SetValue(bunnyStreamSyncProperty.Alias, null);
            isUpdated = isUpdated || node.IsPropertyDirty(bunnyStreamSyncProperty.Alias);
        }

        return isUpdated;
    }
}
