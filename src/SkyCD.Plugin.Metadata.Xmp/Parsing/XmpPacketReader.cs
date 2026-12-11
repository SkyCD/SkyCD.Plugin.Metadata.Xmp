using System;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Properties;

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
