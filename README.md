# XMP Sidecar Metadata for SkyCD

Read keywords, descriptions and ratings carried by standalone XMP sidecars.

## Install and use

Open **Options → Plugins → Browse** in SkyCD 3. Search for **XMP Sidecar Metadata**, install it, and restart SkyCD. Scan or rescan the media you want the plugin to inspect.

## Supported formats

- [Adobe XMP sidecar (`.xmp`)](https://developer.adobe.com/xmp/docs/xmp-specifications/)

## Run the tests

With the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source, run:

    dotnet test tests/SkyCD.Plugin.Metadata.Xmp.Tests/SkyCD.Plugin.Metadata.Xmp.Tests.csproj -c Release

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses.

## Use the packet reader from another plugin

Implement `IRequiredPluginConsumer` with provider ID `SkyCD.Plugin.Xmp` and
request the `IXmpPacketReader` capability from the provider's service container.
Pass the embedded packet to `ReadPacket` to get its keywords, comment and rating.
