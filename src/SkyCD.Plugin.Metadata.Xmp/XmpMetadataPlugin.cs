using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Xmp.Models;
using SkyCD.Plugin.Metadata.Xmp.Parsing;

namespace SkyCD.Plugin.Metadata.Xmp;

/// <summary>
/// Publishes the keywords, description and rating stored in a standalone XMP sidecar. The packet is read
/// from a bounded prefix; malformed XML yields no values instead of failing the item. XMP embedded inside an
/// image or TIFF is read by the plugin that claims that container, so a sidecar is the only source claimed
/// here.
/// </summary>
public sealed class XmpMetadataPlugin : IMetadataGatherer, IXmpPacketReader
{
    public string SourceId => OutputSchemaId;
    public string DisplayName => "Xmp Metadata";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private const int ProviderPriority = 10;

    /// <summary>Sidecars are text; the packet itself is expected well inside this bound.</summary>
    private const int MaxScanBytes = 1024 * 1024;

    public string OutputSchemaId => XmpSchema.SchemaId;
    public int OutputSchemaVersion => XmpSchema.SchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => XmpSchema.SchemaPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => null;
    public IReadOnlyList<string> SupportedExtensions => XmpSchema.Extensions;
    public IReadOnlyList<string> SupportedContentTypes => XmpSchema.ContentTypes;
    public int GatheringPriority => ProviderPriority;
    public bool IsOptIn => false;

    public XmpPacketMetadata? ReadPacket(ReadOnlySpan<byte> packet) =>
        XmpMetadataReader.TryRead(packet, out var metadata) ? metadata : null;

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var prefix = input.OpenFileStream(0, MaxScanBytes);
        var data = new byte[prefix.Length];
        var read = await prefix.ReadAtLeastAsync(data, data.Length, throwOnEndOfStream: false, cancellationToken)
            .ConfigureAwait(false);
        input.Progress?.Report(new MediaProgress(0.6));

        try
        {
            XmpPacketReader.Read(data.AsSpan(0, read), properties);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A damaged packet must never fail the item; the catalog keeps the sidecar without values.
        }

        input.Progress?.Report(new MediaProgress(1));
        return MetadataGatheringResult.Success(SourceId);
    }
}
