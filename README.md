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

Reference the `SkyCD.Plugin.Metadata.Xmp` NuGet package for compilation and exclude
its runtime assets. Declare `[assembly: RequiredPlugin("SkyCD.Plugin.Xmp")]` so
SkyCD activates the consumer only when the installed XMP plugin is enabled. Use
`XmpMetadataReader.TryReadPacket` in the `SkyCD.Plugin.Metadata.Xmp.Parsing`
namespace to read an embedded packet's keywords, comment and rating.
