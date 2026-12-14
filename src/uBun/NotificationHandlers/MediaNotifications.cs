using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using uBun.Services;

namespace uBun.NotificationHandlers;

public class MediaNotifications
    : NotificationHandlerBase,
        INotificationAsyncHandler<MediaSavingNotification>,
        INotificationAsyncHandler<MediaDeletedNotification>
{
    [Microsoft.Extensions.DependencyInjection.ActivatorUtilitiesConstructor]
    public MediaNotifications(
        ILogger<MediaNotifications> logger,
        IDataTypeService dataTypeService,
        IBunnyStreamService bunnyStreamService,
        MediaFileManager mediaFileManager,
        SyncStore store
    ) : this(logger, dataTypeService, bunnyStreamService, mediaFileManager) => Store = store;

    public MediaNotifications(
        ILogger<MediaNotifications> logger,
        IDataTypeService dataTypeService,
        IBunnyStreamService bunnyStreamService,
        MediaFileManager mediaFileManager
    )
        : base(logger, dataTypeService, bunnyStreamService, mediaFileManager) { }

    public async Task HandleAsync(
        MediaSavingNotification notification,
        CancellationToken cancellationToken
    ) => await ProcessBatch(notification.SavedEntities, TrySyncUploadFilesToBunnyStream, cancellationToken);

    public async Task HandleAsync(
        MediaDeletedNotification notification,
        CancellationToken cancellationToken
    ) => await ProcessBatch(notification.DeletedEntities, TryDeleteSyncedUploadFilesFromBunnyStream, cancellationToken);
}
