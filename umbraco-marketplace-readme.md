# uBun

uBun automatically synchronizes video files uploaded to Umbraco with Bunny Stream.

When an editor saves a media item, uBun creates or replaces the corresponding video in Bunny Stream and stores the Bunny video ID and playback URLs on the Umbraco item. This lets you keep the original upload in Umbraco while delivering the video through Bunny Stream's player or CDN.

## Highlights

- Synchronizes local Umbraco video uploads to a Bunny Stream library.
- Shows the Bunny Stream processing status directly in the Umbraco backoffice.
- Stores the Bunny video ID, HLS URL, and embed URL for use in templates.
- Removes the previously synchronized Bunny video when an uploaded video is replaced or deleted.
- Works with media, content, and member types.

## Requirements

- Umbraco CMS 18 or later
- A Bunny.net account with a Bunny Stream video library
- The Stream API key for that library

## Installation

Install the package from NuGet:

```sh
dotnet add package Umbraco.Community.uBun
```

Configure the Bunny Stream library in `appsettings.json`:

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

Keep the API key in a secret store or environment variable in deployed environments.

## Configuration in Umbraco

1. Create a data type using the **Bunny Stream Sync** property editor.
2. Set **Upload Property Alias** to the alias of the Umbraco upload property containing the video.
3. Add both properties to the same media, content, or member type.
4. Save the item to start synchronization.

The property editor reports whether the Bunny video is still being prepared or is ready for playback. The synchronized value exposes the Bunny video ID, HLS URL, and embeddable player URL to your templates.

For complete configuration, embedding examples, and troubleshooting, see the [project documentation](https://github.com/skttl/umbraco-ubun#readme).
