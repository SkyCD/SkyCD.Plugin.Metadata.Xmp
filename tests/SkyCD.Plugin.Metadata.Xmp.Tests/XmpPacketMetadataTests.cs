using System;
using SkyCD.Plugin.Metadata.Xmp.Models;
using Xunit;

namespace SkyCD.Plugin.Metadata.Xmp.Tests;

public sealed class XmpPacketMetadataTests
{
    [Fact]
    public void ConstructorPreservesDefaults()
    {
        var metadata = new XmpPacketMetadata(["keyword"], "Comment", 4);

        Assert.Equal(["keyword"], metadata.Keywords);
        Assert.Equal("Comment", metadata.Comment);
        Assert.Equal(4, metadata.Rating);
        Assert.Null(metadata.Title);
        Assert.Empty(metadata.Creators);
        Assert.Null(metadata.Rights);
        Assert.Null(metadata.CapturedAt);
        Assert.Null(metadata.CreatedAt);
        Assert.Null(metadata.CreatorTool);
    }

    [Fact]
    public void InitPropertiesParticipateInEquality()
    {
        var captured = new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.Zero);
        var created = new DateTimeOffset(2024, 5, 1, 0, 0, 0, TimeSpan.Zero);
        var metadata = new XmpPacketMetadata([], null, null)
        {
            Title = "Title",
            Creators = ["Creator One", "Creator Two"],
            Rights = "Copyright",
            CapturedAt = captured,
            CreatedAt = created,
            CreatorTool = "Tool"
        };

        Assert.Equal("Title", metadata.Title);
        Assert.Equal(["Creator One", "Creator Two"], metadata.Creators);
        Assert.Equal("Copyright", metadata.Rights);
        Assert.Equal(captured, metadata.CapturedAt);
        Assert.Equal(created, metadata.CreatedAt);
        Assert.Equal("Tool", metadata.CreatorTool);
        Assert.Equal(metadata, metadata with { });
        Assert.NotEqual(metadata, metadata with { Title = "Other" });
        Assert.NotEqual(metadata, metadata with { Creators = ["Other"] });
    }

}
