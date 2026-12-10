using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Capabilities.Properties;

namespace SkyCD.Plugin.Metadata.Xmp.Models;

/// <summary>
/// Stable schema identity, field keys and claimed source types published by the XMP plugin. Field keys and
/// their meaning are part of the cached-data contract, because the host keys stored results by schema id and
/// version.
/// </summary>
public static class XmpSchema
{
    public const string SchemaId = "skycd.xmp.metadata";
    public const int SchemaVersion = 3;

    public const string Tags = KnownPropertyKeys.Tags;
    public const string Comment = KnownPropertyKeys.Comment;
    public const string Rating = KnownPropertyKeys.Rating;

    /// <summary>Standalone XMP sidecars, as written by Lightroom, Bridge, digiKam and similar tools.</summary>
    public static readonly IReadOnlyList<string> Extensions = [".xmp"];

    public static readonly IReadOnlyList<string> ContentTypes = ["application/rdf+xml"];

    public static MediaMetadataSchema Schema { get; } =
        new(SchemaId, SchemaVersion,
        [
            new MediaMetadataField(Tags),
            new MediaMetadataField(Comment),
            new MediaMetadataField(Rating)
        ]);
}
