[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.Xmp?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.Xmp?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Xmp/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.Xmp/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Xmp/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.Xmp/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Xmp/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# XMP Sidecar Metadata

SkyCD can show the keywords, descriptions and star ratings that photo tools store in XMP sidecar files. XMP (Extensible Metadata Platform) is [Adobe's standard](https://developer.adobe.com/xmp/docs/xmp-specifications/) for these details, and a sidecar is a small `.xmp` file written next to a photo. This plugin reads those files while SkyCD scans, so the values appear in each item's Properties (Alt+Enter) as tags, comment and stars. It only reads; it never edits the sidecar or your photos.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "XMP Sidecar Metadata" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.Xmp.<version>.nupkg` from the [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Xmp/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the files from its `lib/net10.0/` folder into a new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

The plugin is also published to the SkyCD GitHub Packages NuGet feed, so a private deployment can install it from there.

## What this plugin supports

No configuration is needed: the plugin joins the metadata gathering SkyCD runs when it scans a folder. It claims `.xmp` files and reads these values from each sidecar:

- **Keywords** become tags: the `dc:subject` list and the `pdf:Keywords` string, split on commas and semicolons, are combined into one tag list.
- **Description** becomes the comment: the `dc:description` text, preferring the `x-default` language, with the `exif:UserComment` value as a fallback.
- **Rating** becomes stars: `xmp:Rating` uses a 0-5 star scale, and the Microsoft Photo `Rating` (0-99) is converted to stars. A zero or rejected rating is left out.
- **Title and rights** come from `dc:title` and `dc:rights`, preferring the `x-default` language.
- **Creators** come from the `dc:creator` list and become the author name, joined with a semicolon and a space when several values are present.
- **Dates** come from `photoshop:DateCreated`, `xmp:CreateDate` and `dc:date`: the first available capture date fills the captured date, and `xmp:CreateDate` (then `dc:date`) fills the creation date.
- **Creator tool** comes from `xmp:CreatorTool` and becomes the software name.

These are the sidecars written by tools such as [Adobe Lightroom Classic](https://www.adobe.com/products/photoshop-lightroom-classic.html), [Adobe Bridge](https://www.adobe.com/products/bridge.html) and [digiKam](https://www.digikam.org/).

## Not supported

- XMP embedded inside an image or TIFF file is not read here; the plugin that claims that container reads it. For pictures, that is Image Preview and Metadata.
- Only the properties listed above are read; other schemas in the packet are ignored.
- Only the first 1 MB of a sidecar is scanned; a packet that starts beyond that point is missed.
- A damaged packet yields no values: the sidecar stays in the catalog without metadata, and the scan does not fail on it.
- The plugin never writes anything back to a sidecar or to a photo.

## API

The plugin also publishes its packet reader for other plugins. Declare `[assembly: RequiredPlugin("SkyCD.Plugin.Xmp")]`, inject `IPluginServiceContainer` into the consumer, request the plugin-owned `SkyCD.Plugin.Metadata.Xmp.Parsing.IXmpPacketReader` capability from the container, and pass an embedded packet to `ReadPacket` to get its keywords, comment, rating, title, creators, rights, dates and creator tool as an `XmpPacketMetadata`. Image Preview and Metadata uses this reader for the XMP packets embedded in picture files.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Xmp/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: install the current .NET SDK (the version this repository pins is in `global.json`). The plugin builds from the published `SkyCD.SDK` package, so no SkyCD checkout is needed. Restore requires access to the SkyCD GitHub Packages feed configured in `NuGet.Config`.
- Build and test: `dotnet build src/SkyCD.Plugin.Metadata.Xmp/SkyCD.Plugin.Metadata.Xmp.csproj -c Release` and `dotnet test tests/SkyCD.Plugin.Metadata.Xmp.Tests/SkyCD.Plugin.Metadata.Xmp.Tests.csproj -c Release`.
- The tests build packets in memory (`XmpFixtures`), so no sample sidecar files are needed.