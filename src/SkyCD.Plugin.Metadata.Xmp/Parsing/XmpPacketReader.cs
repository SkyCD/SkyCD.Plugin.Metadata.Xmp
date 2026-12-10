using System;
using SkyCD.SDK.Capabilities.Properties;

namespace SkyCD.Plugin.Metadata.Xmp.Parsing;

/// <summary>Locates a sidecar packet and publishes its catalog properties.</summary>
internal static class XmpPacketReader
{
    public static void Read(ReadOnlySpan<byte> data, PropertiesCollection properties)
    {
        if (!XmpPacketLocator.TryLocate(data, out var packet) ||
            !XmpMetadataReader.TryRead(packet, out var metadata))
        {
            return;
        }

        properties[KnownPropertyKeys.Tags] = string.Join("; ", metadata.Keywords);
        properties[KnownPropertyKeys.Comment] = metadata.Comment;
        properties[KnownPropertyKeys.Rating] = ToStars(metadata.Rating);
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
