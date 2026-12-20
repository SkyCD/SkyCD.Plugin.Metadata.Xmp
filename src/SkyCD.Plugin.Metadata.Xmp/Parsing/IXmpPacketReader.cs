using System;
using SkyCD.SDK.Capabilities;
using SkyCD.Plugin.Metadata.Xmp.Models;

namespace SkyCD.Plugin.Metadata.Xmp.Parsing;

/// <summary>Reads portable descriptive metadata from an XMP packet supplied by a container reader.</summary>
public interface IXmpPacketReader : IPluginCapability
{
    /// <summary>Reads an XMP packet, or returns <see langword="null"/> when it cannot be read.</summary>
    XmpPacketMetadata? ReadPacket(ReadOnlySpan<byte> packet);
}
