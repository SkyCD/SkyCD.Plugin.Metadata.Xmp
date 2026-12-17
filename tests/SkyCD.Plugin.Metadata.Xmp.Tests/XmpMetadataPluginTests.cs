using SkyCD.SDK.Properties;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using Xunit;
using SkyCD.Plugin.Metadata.Xmp.Models;

namespace SkyCD.Plugin.Metadata.Xmp.Tests;

/// <summary>
/// Covers the keywords, description and rating stored in a standalone XMP sidecar. Packets embedded inside
/// images or TIFF files are read by the plugins that claim those containers.
/// </summary>
public sealed class XmpMetadataPluginTests
{
    [Fact]
    public async Task Sidecar_ProvidesKeywordsDescriptionAndRating()
    {
        var data = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(
            keywords: ["sidecar", "travel"],
            description: "Copenhagen harbour",
            rating: 3));

        var values = await ExtractAsync(data);

        Assert.Equal("sidecar; travel", Text(values, KnownPropertyKeys.Tags));
        Assert.Equal("Copenhagen harbour", Text(values, KnownPropertyKeys.Comment));
        Assert.Equal(3L, Integer(values, KnownPropertyKeys.Rating));
    }

    [Fact]
    public async Task Sidecar_ProvidesStandardFields()
    {
        var data = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(
            title: "Harbour",
            creators: ["Creator One", "Creator Two"],
            rights: "Copyright SkyCD",
            photoshopDateCreated: "2024-05-01T10:00:00+02:00",
            createDate: "2024-05-06T07:08:09+02:00",
            creatorTool: "Lightroom Classic"));

        var values = await ExtractAsync(data);

        Assert.Equal("Harbour", Text(values, KnownPropertyKeys.Title));
        Assert.Equal("Creator One; Creator Two", Text(values, KnownPropertyKeys.Author));
        Assert.Equal("Copyright SkyCD", Text(values, KnownPropertyKeys.Rights));
        Assert.Equal(new DateTimeOffset(2024, 5, 1, 10, 0, 0, TimeSpan.FromHours(2)),
            Assert.IsType<DateTimeOffset>(values[KnownPropertyKeys.CapturedAt]));
        Assert.Equal("2024-05-06T07:08:09.0000000+02:00", Text(values, KnownPropertyKeys.CreationTime));
        Assert.Equal("Lightroom Classic", Text(values, KnownPropertyKeys.Software));
    }

    [Fact]
    public async Task Sidecar_WritesOnlyPresentFields()
    {
        var data = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(title: "Harbour"));

        var values = await ExtractAsync(data);

        Assert.Equal([KnownPropertyKeys.Title], values.Keys);
        Assert.Equal("Harbour", Text(values, KnownPropertyKeys.Title));
    }

    [Fact]
    public async Task RejectedRating_IsOmitted()
    {
        var data = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(rating: -1));

        var result = await ExtractAsync(data);

        Assert.Empty(result);
    }

    [Fact]
    public async Task PdfKeywords_AreSplitIntoSeparateTags()
    {
        var data = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(pdfKeywords: "invoice, scanned"));

        var values = await ExtractAsync(data);

        Assert.Equal("invoice; scanned", Text(values, KnownPropertyKeys.Tags));
    }

    [Fact]
    public async Task MicrosoftRating_IsConvertedToStars()
    {
        var data = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(microsoftRating: 80));

        var values = await ExtractAsync(data);

        Assert.Equal(4L, Integer(values, KnownPropertyKeys.Rating));
    }

    [Theory]
    [InlineData("plain text that is not a packet")]
    [InlineData("<?xpacket begin=\"\uFEFF\"?><x:xmpmeta><rdf:RDF><rdf:Description>")]
    [InlineData("<rdf:RDF><broken>")]
    public async Task MalformedInput_ReturnsNoValuesWithoutFailing(string payload)
    {
        var result = await ExtractAsync(Encoding.UTF8.GetBytes(payload));

        Assert.Empty(result);
    }

    [Fact]
    public async Task EmptySource_ReturnsNoValues()
    {
        var result = await ExtractAsync([]);

        Assert.Empty(result);
    }

    [Fact]
    public async Task OnlyTheBoundedPrefixIsScanned()
    {
        var filler = new byte[1024 * 1024];
        var packet = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(keywords: ["beyond the prefix"]));
        var data = new byte[filler.Length + packet.Length];
        filler.CopyTo(data, 0);
        packet.CopyTo(data, filler.Length);

        var result = await ExtractAsync(data);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Cancellation_Propagates()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var data = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(keywords: ["done"]));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ExtractAsync(data, token: cancellation.Token));
    }

    [Fact]
    public async Task Progress_ReachesCompletion()
    {
        var reports = new RecordingProgress();
        var data = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(keywords: ["done"]));
        await ExtractAsync(data, reports);

        Assert.NotEmpty(reports.Fractions);
        Assert.Equal(1, reports.Fractions[^1]);
    }

    [Fact]
    public void Descriptor_ClaimsOnlySidecars()
    {
        var descriptor = new XmpMetadataPlugin();

        Assert.Equal([".xmp"], descriptor.SupportedExtensions);
        Assert.Equal(["application/rdf+xml"], descriptor.SupportedContentTypes);

    }

    private static async Task<Dictionary<string, object>> ExtractAsync(byte[] data,
        IProgress<MediaProgress>? progress = null, CancellationToken token = default)
    {
        using var source = new MemoryStream(data, writable: false);
        using var input = new MetadataGatheringInput("sidecar.xmp", source) { Progress = progress };
        var properties = new Dictionary<string, object>();
        var result = await new XmpMetadataPlugin().GatherAsync(MetadataTarget.Text("sidecar.xmp"), properties, input, token);
        Assert.False(result.Skipped);
        return properties;
    }

    private static string? Text(IReadOnlyDictionary<string, object> values, string key) =>
        values.TryGetValue(key, out var value) ? Assert.IsType<string>(value) : null;

    private static long? Integer(IReadOnlyDictionary<string, object> values, string key) =>
        values.TryGetValue(key, out var value) ? Assert.IsType<long>(value) : null;

    private sealed class RecordingProgress : IProgress<MediaProgress>
    {
        public List<double> Fractions { get; } = [];

        public void Report(MediaProgress value) => Fractions.Add(value.Fraction);
    }
}
