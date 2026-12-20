using System;
using System.Collections.Generic;

namespace SkyCD.Plugin.Metadata.Xmp.Models;

/// <summary>Portable descriptive metadata read from an XMP packet.</summary>
/// <param name="Keywords">Keywords in packet order.</param>
/// <param name="Comment">The default description or user comment.</param>
/// <param name="Rating">The stored rating. Microsoft Photo ratings use a 0–99 scale.</param>
public sealed record XmpPacketMetadata(IReadOnlyList<string> Keywords, string? Comment, int? Rating)
{
    /// <summary>The default title, when the packet provides one.</summary>
    public string? Title { get; init; }

    /// <summary>Creators in packet order, matching the catalog's author and artist fields.</summary>
    public IReadOnlyList<string> Creators { get; init; } = [];

    /// <summary>The copyright or usage-rights statement.</summary>
    public string? Rights { get; init; }

    /// <summary>The capture timestamp, when the packet carries a valid offset-aware date.</summary>
    public DateTimeOffset? CapturedAt { get; init; }

    /// <summary>The creation timestamp, when the packet carries a valid offset-aware date.</summary>
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>The name of the application that created or last wrote the packet.</summary>
    public string? CreatorTool { get; init; }
}
