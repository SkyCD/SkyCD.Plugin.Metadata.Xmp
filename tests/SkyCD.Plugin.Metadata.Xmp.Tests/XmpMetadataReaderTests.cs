using System;
using System.Text;
using Xunit;
using SkyCD.Plugin.Metadata.Xmp.Parsing;

namespace SkyCD.Plugin.Metadata.Xmp.Tests;

public sealed class XmpMetadataReaderTests
{
    [Fact]
    public void LocalizedAlt_PrefersXDefaultOverTheFirstEntry()
    {
        const string packet = """
            <?xpacket begin=""?>
            <x:xmpmeta xmlns:x="adobe:ns:meta/">
              <rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#">
                <rdf:Description xmlns:dc="http://purl.org/dc/elements/1.1/">
                  <dc:description>
                    <rdf:Alt>
                      <rdf:li xml:lang="fr">Soleil couchant</rdf:li>
                      <rdf:li xml:lang="x-default">Sunset</rdf:li>
                    </rdf:Alt>
                  </dc:description>
                </rdf:Description>
              </rdf:RDF>
            </x:xmpmeta>
            <?xpacket end="w"?>
            """;

        var data = Encoding.UTF8.GetBytes(packet);

        Assert.True(XmpPacketLocator.TryLocate(data, out var located));
        var metadata = Assert.IsType<SkyCD.Plugin.Metadata.Xmp.Models.XmpPacketMetadata>(
            new XmpMetadataPlugin().ReadPacket(located));
        Assert.Equal("Sunset", metadata.Comment);
    }

    [Fact]
    public void BareRdf_WithoutXpacketWrapper_IsLocated()
    {
        const string packet = """
            <rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#"
                     xmlns:dc="http://purl.org/dc/elements/1.1/">
              <rdf:Description>
                <dc:subject><rdf:Bag><rdf:li>bare</rdf:li></rdf:Bag></dc:subject>
              </rdf:Description>
            </rdf:RDF>
            """;

        var data = Encoding.UTF8.GetBytes(packet);

        Assert.True(XmpPacketLocator.TryLocate(data, out var located));
        var metadata = Assert.IsType<SkyCD.Plugin.Metadata.Xmp.Models.XmpPacketMetadata>(
            new XmpMetadataPlugin().ReadPacket(located));
        Assert.Equal(["bare"], metadata.Keywords);
    }

    [Fact]
    public void LocalizedAlt_PrefersXDefaultForTitleAndRights()
    {
        var data = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(
            title: "Sunset",
            localizedTitle: "Coucher de soleil",
            rights: "All rights reserved",
            localizedRights: "Tous droits reserves"));

        Assert.True(XmpPacketLocator.TryLocate(data, out var located));
        var metadata = Assert.IsType<SkyCD.Plugin.Metadata.Xmp.Models.XmpPacketMetadata>(
            new XmpMetadataPlugin().ReadPacket(located));
        Assert.Equal("Sunset", metadata.Title);
        Assert.Equal("All rights reserved", metadata.Rights);
    }

    [Fact]
    public void StandardFields_AreReadFromTheirNamespaces()
    {
        var data = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(
            title: "Harbour",
            creators: ["Creator One", "Creator Two"],
            rights: "Copyright SkyCD",
            createDate: "2024-05-06T07:08:09+02:00",
            photoshopDateCreated: "2024-05-01T10:00:00+02:00",
            dates: ["2024-04-01"],
            creatorTool: "Lightroom Classic"));

        Assert.True(XmpPacketLocator.TryLocate(data, out var located));
        var metadata = Assert.IsType<SkyCD.Plugin.Metadata.Xmp.Models.XmpPacketMetadata>(
            new XmpMetadataPlugin().ReadPacket(located));
        Assert.Equal("Harbour", metadata.Title);
        Assert.Equal(["Creator One", "Creator Two"], metadata.Creators);
        Assert.Equal("Copyright SkyCD", metadata.Rights);
        Assert.Equal(new DateTimeOffset(2024, 5, 1, 10, 0, 0, TimeSpan.FromHours(2)), metadata.CapturedAt);
        Assert.Equal(new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.FromHours(2)), metadata.CreatedAt);
        Assert.Equal("Lightroom Classic", metadata.CreatorTool);
    }

    [Fact]
    public void DateFallbacks_UseXmpAndDcDateWhenSpecializedFieldsAreAbsent()
    {
        var xmpDate = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(createDate: "2024-05-06T07:08:09Z"));
        var dcDate = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(dates: ["invalid", "2024-04-01T00:00:00Z"]));
        var plugin = new XmpMetadataPlugin();

        Assert.True(XmpPacketLocator.TryLocate(xmpDate, out var xmpPacket));
        var fromXmp = Assert.IsType<SkyCD.Plugin.Metadata.Xmp.Models.XmpPacketMetadata>(
            plugin.ReadPacket(xmpPacket));
        Assert.Equal(new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.Zero), fromXmp.CapturedAt);
        Assert.Equal(fromXmp.CapturedAt, fromXmp.CreatedAt);

        Assert.True(XmpPacketLocator.TryLocate(dcDate, out var dcPacket));
        var fromDc = Assert.IsType<SkyCD.Plugin.Metadata.Xmp.Models.XmpPacketMetadata>(
            plugin.ReadPacket(dcPacket));
        Assert.Equal(new DateTimeOffset(2024, 4, 1, 0, 0, 0, TimeSpan.Zero), fromDc.CapturedAt);
        Assert.Equal(fromDc.CapturedAt, fromDc.CreatedAt);
    }

    [Fact]
    public void InvalidDateAndEmptyText_LeaveNewFieldsAbsent()
    {
        var data = Encoding.UTF8.GetBytes(XmpFixtures.Xmp(
            keywords: ["kept"],
            createDate: "not a date",
            title: "   ",
            rights: ""));

        Assert.True(XmpPacketLocator.TryLocate(data, out var located));
        var metadata = Assert.IsType<SkyCD.Plugin.Metadata.Xmp.Models.XmpPacketMetadata>(
            new XmpMetadataPlugin().ReadPacket(located));
        Assert.Equal(["kept"], metadata.Keywords);
        Assert.Null(metadata.Title);
        Assert.Null(metadata.Rights);
        Assert.Null(metadata.CapturedAt);
        Assert.Null(metadata.CreatedAt);
        Assert.Empty(metadata.Creators);
        Assert.Null(metadata.CreatorTool);
    }

    [Fact]
    public void InvalidXml_YieldsNoMetadata()
    {
        var reader = new XmpMetadataPlugin();
        Assert.Null(reader.ReadPacket(Encoding.UTF8.GetBytes("<rdf:RDF><broken>")));
    }

    [Fact]
    public void MissingPacket_IsNotLocated()
    {
        Assert.False(XmpPacketLocator.TryLocate(Encoding.UTF8.GetBytes("no metadata here"), out _));
    }
}
