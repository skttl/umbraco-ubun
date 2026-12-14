# uBun

[![Downloads](https://img.shields.io/nuget/dt/Umbraco.Community.uBun?color=cc9900)](https://www.nuget.org/packages/Umbraco.Community.uBun/)
[![NuGet](https://img.shields.io/nuget/vpre/Umbraco.Community.uBun?color=0273B3)](https://www.nuget.org/packages/Umbraco.Community.uBun)
[![GitHub license](https://img.shields.io/github/license/skttl/umbraco-ubun?color=8AB803)](../LICENSE)

uBun synchronizes video files from Umbraco with Bunny Stream. When an editor saves a video, uBun creates a Bunny Stream video, uploads the file, and stores the Bunny video ID and playback URLs on the Umbraco item.

## Background uploads

Saving an item queues the transfer. The built-in uploader streams one video at a time per application instance. Jobs and processing checkpoints are stored in Umbraco's key-value store. Workers need access to the same media storage as the backoffice.

**Upgrade note**  Video IDs and playback data can be absent or refer to the previous video immediately after a save. Handle missing playback data in templates and integrations. Once the provider reports the video ready, the worker saves the result automatically. This can create a new draft and trigger save notifications. The worker never publishes content. A published pending value resolves through the property value converter.

The editor pauses status checks in hidden tabs and stops automatic polling after 15 minutes. Click the status to refresh. Processing continues on the server. After a failed job, check the provider configuration and save the item again to retry.

## Requirements

- Umbraco CMS 19.0.0 or newer within version 19
- .NET 11 SDK for building, .NET 11 runtime for hosting
- Node.js 24.13 or newer and npm 11 or newer for building the backoffice client
- A Bunny.net account
- A Bunny Stream video library
- The Stream API key for that library

## Installation

Install the package in your Umbraco project:

```sh
dotnet add package Umbraco.Community.uBun
```

## Bunny Stream configuration

Add the following section to `appsettings.json`. Keep the API key in a secret store or an environment variable in deployed environments.

```json
{
  "Umbraco": {
    "BunnyStream": {
      "ApiBasePath": "https://video.bunnycdn.com",
      "LibraryId": 123456,
      "ApiKey": "YOUR_STREAM_API_KEY",
      "PullZoneHostname": "vz-xxxxxxxx-xxx.b-cdn.net"
    }
  }
}
```

`LibraryId` is the numeric ID of the Bunny Stream library. `ApiKey` is the Stream API key belonging to that library. `PullZoneHostname` is the hostname used to build the HLS playback URL. Copy the exact hostname from the library's API or CDN settings.

The same settings can be supplied with environment variables:

```text
Umbraco__BunnyStream__ApiBasePath=https://video.bunnycdn.com
Umbraco__BunnyStream__LibraryId=123456
Umbraco__BunnyStream__ApiKey=YOUR_STREAM_API_KEY
Umbraco__BunnyStream__PullZoneHostname=vz-xxxxxxxx-xxx.b-cdn.net
```

Create and upload videos through Bunny Stream's HTTP API by following the [Bunny Stream upload guide](https://support.bunny.net/hc/en-us/articles/360021070999-Uploading-videos-through-our-HTTP-API). You can find the Stream API key in the API section of the selected video library. See [How to find your Stream API key](https://support.bunny.net/hc/en-us/articles/13503339878684-How-to-find-your-stream-API-key).

<!-- Screenshot needed: Bunny.net Stream dashboard showing the selected video library, numeric Library ID, API key location, and Pull Zone hostname. Do not include the actual API key in the screenshot. -->

![Bunny Stream library ID](../docs/bunny_stream_library.png)

## Add the property editor

uBun adds a `Bunny Stream Sync` property editor to the Umbraco backoffice. It links a local Umbraco upload property to a Bunny Stream video.

1. Open **Settings > Data Types** in the Umbraco backoffice.
2. Create a data type using the **Bunny Stream Sync** property editor.
3. In **Upload Property Alias**, enter the alias of the Upload property that contains the video file.
4. Add the new data type to the same media, content, or member type as the Upload property.
5. Save the data type and the content type.

The upload property and the Bunny Stream Sync property must be on the same content type. The upload property should contain a local Umbraco media file that Bunny Stream can process.

![Bunny Stream Sync data type settings](../docs/umbraco_bunny_stream_data_type.png)

For background on Umbraco data types, see the [Umbraco data types documentation](https://docs.umbraco.com/umbraco-cms/fundamentals/data/data-types).

## Upload and synchronization

When an editor saves an item, uBun checks whether the configured upload property changed. If it did, uBun:

1. Deletes the previously linked Bunny video, if one exists.
2. Creates a new video in the configured Bunny Stream library.
3. Uploads the local file as binary data.
4. Stores the Bunny video ID and playback URLs in the sync property.

When the video is still being processed, the backoffice editor polls Bunny Stream and shows a `Preparing` status. A ready video shows `Ready`. Encoding failures and missing videos are shown as errors.

For a video that existed before the sync property was added, save the media item again to trigger synchronization.

![Synchronized Bunny Stream video in Umbraco](../docs/umbraco_bunny_stream_media.png)

## Stored value

The sync property stores a JSON value that is converted to `uBun.Models.BunnyStreamValue` in .NET and `BunnyStreamValue` in TypeScript:

```json
{
  "Src": "/media/example/video.mp4",
  "VideoId": "00000000-0000-0000-0000-000000000000",
  "HlsUrl": "https://vz-xxxxxxxx-xxx.b-cdn.net/VIDEO_ID/playlist.m3u8",
  "EmbedUrl": "https://player.mediadelivery.net/embed/123456/VIDEO_ID"
}
```

The `Src` value points to the original local Umbraco file. `VideoId` is the Bunny Stream video GUID. `HlsUrl` is suitable for an HLS-compatible player. `EmbedUrl` points to Bunny's embeddable player.

## Embed a video

The generated value can be used with Bunny's player:

```cshtml
@if (Model.BunnyVideo is not null)
{
    <iframe
        src="@Model.BunnyVideo.EmbedUrl"
        style="width: 100%; border: none; aspect-ratio: 16/9;"
        allow="accelerometer; gyroscope; autoplay; encrypted-media; picture-in-picture;"
        allowfullscreen>
    </iframe>
}
```

Or use the HLS URL with a player that supports HLS:

```cshtml
<video controls width="720">
    <source src="@Model.BunnyVideo?.HlsUrl" type="application/x-mpegURL" />
</video>
```

See Bunny's documentation for [embedding videos](https://bunny.net/docs/stream/embedding.md) and [video storage URLs](https://bunny.net/docs/stream/storage-structure.md).

## Troubleshooting

### Nothing is uploaded

- Check that `Umbraco:BunnyStream:LibraryId` is the numeric ID of a real Bunny Stream library.
- Check that the API key belongs to that library and has permission to upload and manage videos.
- Confirm that the Bunny Stream Sync property and the upload property are on the same content type.
- Confirm that **Upload Property Alias** exactly matches the upload property's alias.
- Check the Umbraco logs for the Bunny Stream request error.

### The status stays at Preparing

Bunny Stream processes the uploaded file asynchronously. Check the video directly in the Bunny Stream library. If Bunny reports an encoding error, inspect the source file and the supported [video formats and limits](https://bunny.net/docs/stream/video-specification.md).

### The player URL does not work

- Check that `PullZoneHostname` is the exact hostname configured for the library.
- Check that the video has reached a playable status.
- If the library uses token authentication or referrer restrictions, configure those rules for the site that embeds the video.

## Contributing

The repository includes a test site for local development. It uses an unattended Umbraco installation. Check `src/uBun.TestSite/appsettings.json` for the local login details and Bunny Stream configuration.
