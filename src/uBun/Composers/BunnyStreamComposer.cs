using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Umbraco.Cms.Api.Common.OpenApi;
using Umbraco.Cms.Api.Management.OpenApi;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Notifications;
using uBun.Configuration;
using uBun.NotificationHandlers;
using uBun.Services;

namespace uBun.Composers;

public class BunnyStreamComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        // load up the settings.
        var options = builder
            .Services.AddOptions<BunnyStreamSettings>()
            .Bind(builder.Config.GetSection(Constants.AppSettingsPath));

        options.ValidateDataAnnotations();

        builder.Services.AddHttpClient();
        builder.Services.AddTransient<SyncStore>();
        builder.Services.AddHostedService<SyncWorker>();
        builder.Services.AddScoped<IBunnyStreamService, BunnyStreamService>();

        builder.AddBackOfficeOpenApiDocument(
            Constants.Swagger.ApiName,
            options => options
                .WithTitle(Constants.Swagger.Title)
                .WithBackOfficeAuthentication()
                .ConfigureOpenApiOptions(openApi =>
                    openApi.AddOperationTransformer<CustomOperationIdTransformer>()
                )
        );

        // media
        builder.AddNotificationAsyncHandler<MediaSavingNotification, MediaNotifications>();
        builder.AddNotificationAsyncHandler<MediaDeletedNotification, MediaNotifications>();

        // content
        builder.AddNotificationHandler<ContentCopyingNotification, ContentNotifications>();
        builder.AddNotificationAsyncHandler<
            ContentDeletedBlueprintNotification,
            ContentNotifications
        >();
        builder.AddNotificationAsyncHandler<ContentDeletedNotification, ContentNotifications>();
        builder.AddNotificationHandler<ContentSavedBlueprintNotification, ContentNotifications>();
        builder.AddNotificationAsyncHandler<ContentSavingNotification, ContentNotifications>();

        // member
        builder.AddNotificationAsyncHandler<MemberDeletedNotification, MemberNotifications>();
        builder.AddNotificationAsyncHandler<MemberSavingNotification, MemberNotifications>();

    }

    // This is used to generate nice operation IDs in our OpenAPI document
    // So that the gnerated TypeScript client has nice method names and not too verbose
    // https://docs.umbraco.com/umbraco-cms/tutorials/creating-a-backoffice-api/umbraco-schema-and-operation-ids#operation-ids
    public class CustomOperationIdTransformer : IOpenApiOperationTransformer
    {
        public Task TransformAsync(
            OpenApiOperation operation,
            OpenApiOperationTransformerContext context,
            CancellationToken cancellationToken
        )
        {
            if (context.Description.ActionDescriptor is ControllerActionDescriptor controllerAction
                && controllerAction.ControllerTypeInfo.Namespace?.StartsWith(
                    "uBun.Controllers",
                    StringComparison.InvariantCultureIgnoreCase
                ) is true)
            {
                operation.OperationId = context.Description.ActionDescriptor.RouteValues["action"];
            }

            return Task.CompletedTask;
        }
    }
}
