using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;
using uBun.Services;

namespace uBun.NotificationHandlers;

public class MemberNotifications
    : NotificationHandlerBase,
        INotificationAsyncHandler<MemberDeletedNotification>,
        INotificationAsyncHandler<MemberSavingNotification>
{
    [Microsoft.Extensions.DependencyInjection.ActivatorUtilitiesConstructor]
    public MemberNotifications(
        ILogger<MemberNotifications> logger,
        IDataTypeService dataTypeService,
        IBunnyStreamService bunnyStreamService,
        MediaFileManager mediaFileManager,
        SyncStore store
    ) : this(logger, dataTypeService, bunnyStreamService, mediaFileManager) => Store = store;

    public MemberNotifications(
        ILogger<MemberNotifications> logger,
        IDataTypeService dataTypeService,
        IBunnyStreamService bunnyStreamService,
        MediaFileManager mediaFileManager
    )
        : base(logger, dataTypeService, bunnyStreamService, mediaFileManager) { }

    public Task HandleAsync(
        MemberDeletedNotification notification,
        CancellationToken cancellationToken
    ) => ProcessBatch(notification.DeletedEntities, TryDeleteSyncedUploadFilesFromBunnyStream, cancellationToken);

    public async Task HandleAsync(
        MemberSavingNotification notification,
        CancellationToken cancellationToken
    ) => await ProcessBatch(notification.SavedEntities, TrySyncUploadFilesToBunnyStream, cancellationToken);
}
