using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using uBun.Services;

namespace uBun.NotificationHandlers;

public class ContentNotifications
    : NotificationHandlerBase,
        INotificationHandler<ContentCopyingNotification>,
        INotificationAsyncHandler<ContentDeletedBlueprintNotification>,
        INotificationAsyncHandler<ContentDeletedNotification>,
        INotificationHandler<ContentSavedBlueprintNotification>,
        INotificationAsyncHandler<ContentSavingNotification>
{
    private readonly IContentService _contentService;

    [Microsoft.Extensions.DependencyInjection.ActivatorUtilitiesConstructor]
    public ContentNotifications(
        ILogger<ContentNotifications> logger,
        IContentService contentService,
        IDataTypeService dataTypeService,
        IBunnyStreamService bunnyStreamService,
        MediaFileManager mediaFileManager,
        SyncStore store
    ) : this(logger, contentService, dataTypeService, bunnyStreamService, mediaFileManager) => Store = store;

    public ContentNotifications(
        ILogger<ContentNotifications> logger,
        IContentService contentService,
        IDataTypeService dataTypeService,
        IBunnyStreamService bunnyStreamService,
        MediaFileManager mediaFileManager
    )
        : base(logger, dataTypeService, bunnyStreamService, mediaFileManager)
    {
        _contentService = contentService;
    }

    public void Handle(ContentCopyingNotification notification) =>
        ResetBunnyStreamValuesWithoutDeleting(notification.Copy);

    public async Task HandleAsync(
        ContentDeletedBlueprintNotification notification,
        CancellationToken cancellationToken
    ) => await ProcessBatch(notification.DeletedBlueprints, TryDeleteSyncedUploadFilesFromBunnyStream, cancellationToken);

    public async Task HandleAsync(
        ContentDeletedNotification notification,
        CancellationToken cancellationToken
    ) => await ProcessBatch(notification.DeletedEntities, TryDeleteSyncedUploadFilesFromBunnyStream, cancellationToken);

    public void Handle(ContentSavedBlueprintNotification notification)
    {
        if (ResetBunnyStreamValuesWithoutDeleting(notification.SavedBlueprint))
        {
            _contentService.SaveBlueprint(
                notification.SavedBlueprint,
                notification.CreatedFromContent
            );
        }
    }

    public async Task HandleAsync(
        ContentSavingNotification notification,
        CancellationToken cancellationToken
    ) => await ProcessBatch(notification.SavedEntities, TrySyncUploadFilesToBunnyStream, cancellationToken);
}
