using System;
using System.Collections.Generic;
using System.Globalization;
using SkyCD.SDK.Database.Catalog.Properties;

namespace SkyCD.Plugin.Metadata.Xmp.Parsing;

/// <summary>Locates a sidecar packet and publishes its catalog properties.</summary>
internal static class XmpPacketReader
{
    public static void Read(ReadOnlySpan<byte> data, IDictionary<string, object> properties)
    {
        if (!XmpPacketLocator.TryLocate(data, out var packet) ||
            !XmpMetadataReader.TryRead(packet, out var metadata))
        {
            return;
        }

        if (metadata.Keywords.Count > 0) properties[KnownPropertyKeys.Tags] = string.Join("; ", metadata.Keywords);
        if (metadata.Comment is { } comment) properties[KnownPropertyKeys.Comment] = comment;
        if (ToStars(metadata.Rating) is { } rating) properties[KnownPropertyKeys.Rating] = rating;
        if (metadata.Title is { } title) properties[KnownPropertyKeys.Title] = title;
        if (metadata.Creators.Count > 0) properties[KnownPropertyKeys.Author] = string.Join("; ", metadata.Creators);
        if (metadata.Rights is { } rights) properties[KnownPropertyKeys.Rights] = rights;
        if (metadata.CapturedAt is { } capturedAt) properties[KnownPropertyKeys.CapturedAt] = capturedAt;
        if (metadata.CreatedAt is { } createdAt)
        {
            properties[KnownPropertyKeys.CreationTime] = createdAt.ToString("O", CultureInfo.InvariantCulture);
        }

        if (metadata.CreatorTool is { } creatorTool) properties[KnownPropertyKeys.Software] = creatorTool;
    }

    private static long? ToStars(int? value) => value switch
    {
        null or <= 0 => null,
        <= 5 => value.Value,
        <= 12 => 1,
        <= 37 => 2,
        <= 62 => 3,
        <= 87 => 4,
        _ => 5
    };
}
