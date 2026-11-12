# Umbraco 19 upgrade

`main` targets Umbraco 19.0.0-rc1 and .NET 11. The previous Umbraco 18 release line is preserved on `v18/main` at commit `34de10c`.

## Build

Install the .NET 11 SDK, Node.js 24.13 or newer, and npm 11 or newer.

```sh
cd src/uBun/Client
npm ci
npm run build
cd ../../..
dotnet build src/uBun.sln --configuration Release
dotnet pack src/uBun/uBun.csproj --configuration Release --output artifacts /p:PackageVersion=19.0.0-rc1
```

The backoffice client sends the session cookie with `credentials: 'include'`. It no longer reads an access token. The custom API route and operation IDs are unchanged.

The package has no custom Examine integration. Its value converter returns a fixed `BunnyStreamValue` model, independent of Data Type configuration. Its editor already updates when its property value changes.

## Before starting an existing test site

- Back up the database. Starting Umbraco 19 runs migrations, after which Umbraco 18 cannot open that database.
- Use uSync 19.0.0-rc1. Review and re-export Data Types after the upgrade. Importing v18 exports can restore old editor aliases and configuration.
- Check templates using the split single/multiple media, URL, dropdown, slider and label editors. Required single-item properties must be mandatory on their content type.
- Review configuration against the official upgrade guide, especially canonical Base64 for the imaging HMAC key, explicit database command timeouts, moved Debug settings and Models Builder mode.
- Review user group access to shared properties and Library blueprints.
- In a disposable test environment, verify login and video status requests, then saving, replacing, deleting and copying videos for media, content and members. Also verify changing editor variants.

Configuration files and databases were not inspected or changed as part of this code upgrade. Do not run an older branch against a database upgraded to v19.

## Verification

- Clean `npm ci` and production build passed with Node.js 24.22.3 and npm 11.19.1.
- The Release solution build passed with .NET SDK 11.0.100, with zero warnings and errors.
- A local `19.0.0-rc1` NuGet package was built, including the rebuilt client assets.
- The release workflow passed actionlint 1.7.7.
- An assert-based client check confirmed that the configured server URL is preserved, cookies are included, and no token provider is configured.
- The test site was not started. Database migrations, browser login and Bunny Stream operations still need a disposable integration environment.

Sources: [Umbraco 19 RC announcement](https://umbraco.com/blog/umbraco-19-release-candidate/), [v19 breaking changes](https://docs.umbraco.com/umbraco-cms/19.latest/get-started/upgrading-and-migrating/version-specific), [cookie authentication for custom requests](https://docs.umbraco.com/umbraco-cms/19.latest/extend-your-project/backoffice-extensions/foundation/fetching-data/fetch-api).
