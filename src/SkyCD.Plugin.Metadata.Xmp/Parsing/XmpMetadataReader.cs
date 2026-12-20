using System;
using System.Collections.Generic;
using System.Globalization;
using XmpCore;
using SkyCD.Plugin.Metadata.Xmp.Models;

namespace SkyCD.Plugin.Metadata.Xmp.Parsing;

/// <summary>
/// Reads the properties file managers agree on: title, creators, description, rights, dates, creator tool,
/// keywords and rating, including localized <c>x-default</c> text and their Microsoft/IPTC counterparts.
/// Parsing is delegated to XmpCore, the XMP toolkit MetadataExtractor already uses, so hostile packets never
/// reach a hand-written XML reader.
/// </summary>
internal static class XmpMetadataReader
{
    private const string DcNamespace = "http://purl.org/dc/elements/1.1/";
    private const string XmpNamespace = "http://ns.adobe.com/xap/1.0/";
    private const string ExifNamespace = "http://ns.adobe.com/exif/1.0/";
    private const string PdfNamespace = "http://ns.adobe.com/pdf/1.3/";
    private const string PhotoshopNamespace = "http://ns.adobe.com/photoshop/1.0/";
    private const string MicrosoftPhotoNamespace = "http://ns.microsoft.com/photo/1.0/";
    private const string DefaultLanguage = "x-default";

    private static readonly XmpPacketMetadata Empty = new([], null, null);

    /// <summary>Parses one located packet; a malformed packet yields no metadata rather than an exception.</summary>
    internal static bool TryRead(ReadOnlySpan<byte> packet, out XmpPacketMetadata metadata)
    {
        metadata = Empty;
        if (packet.IsEmpty)
        {
            return false;
        }

        IXmpMeta parsed;
        try
        {
            parsed = XmpMetaFactory.ParseFromBuffer(packet.ToArray());
        }
        catch (Exception exception) when (exception is XmpException or ArgumentException)
        {
            return false;
        }

        return TryRead(parsed, out metadata);
    }

    /// <summary>Reads the portable properties from a packet the container reader already parsed.</summary>
    private static bool TryRead(IXmpMeta? meta, out XmpPacketMetadata metadata)
    {
        metadata = Empty;
        if (meta is null)
        {
            return false;
        }

        try
        {
            metadata = new XmpPacketMetadata(ReadKeywords(meta), ReadComment(meta), ReadRating(meta))
            {
                Title = ReadText(meta, DcNamespace, "title"),
                Creators = ReadCreators(meta),
                Rights = ReadText(meta, DcNamespace, "rights"),
                CapturedAt = ReadCapturedAt(meta),
                CreatedAt = ReadCreatedAt(meta),
                CreatorTool = NullIfEmpty(Clean(ReadValue(meta, XmpNamespace, "CreatorTool")))
            };
            return true;
        }
        catch (XmpException)
        {
            return false;
        }
    }

    private static string? ReadText(IXmpMeta meta, string schemaNamespace, string propertyName)
    {
        try
        {
            var localized = NullIfEmpty(Clean(
                meta.GetLocalizedText(schemaNamespace, propertyName, null, DefaultLanguage)?.Value));
            if (localized is not null)
            {
                return localized;
            }
        }
        catch (XmpException)
        {
        }

        return NullIfEmpty(Clean(ReadValue(meta, schemaNamespace, propertyName)));
    }

    private static IReadOnlyList<string> ReadCreators(IXmpMeta meta)
    {
        var creators = new List<string>();
        try
        {
            var count = meta.CountArrayItems(DcNamespace, "creator");
            for (var index = 1; index <= count; index++)
            {
                AddKeyword(creators, meta.GetArrayItem(DcNamespace, "creator", index)?.Value);
            }
        }
        catch (XmpException)
        {
        }

        if (creators.Count == 0)
        {
            AddKeyword(creators, ReadValue(meta, DcNamespace, "creator"));
        }

        return creators;
    }

    private static DateTimeOffset? ReadCapturedAt(IXmpMeta meta) =>
        ParseDate(ReadValue(meta, PhotoshopNamespace, "DateCreated")) ??
        ParseDate(ReadValue(meta, XmpNamespace, "CreateDate")) ??
        ReadFirstDate(meta, DcNamespace, "date");

    private static DateTimeOffset? ReadCreatedAt(IXmpMeta meta) =>
        ParseDate(ReadValue(meta, XmpNamespace, "CreateDate")) ??
        ReadFirstDate(meta, DcNamespace, "date");

    private static DateTimeOffset? ReadFirstDate(IXmpMeta meta, string schemaNamespace, string propertyName)
    {
        try
        {
            var count = meta.CountArrayItems(schemaNamespace, propertyName);
            for (var index = 1; index <= count; index++)
            {
                var parsed = ParseDate(meta.GetArrayItem(schemaNamespace, propertyName, index)?.Value);
                if (parsed is not null)
                {
                    return parsed;
                }
            }
        }
        catch (XmpException)
        {
        }

        return ParseDate(ReadValue(meta, schemaNamespace, propertyName));
    }

    private static IReadOnlyList<string> ReadKeywords(IXmpMeta meta)
    {
        var keywords = new List<string>();
        var count = meta.CountArrayItems(DcNamespace, "subject");
        for (var index = 1; index <= count; index++)
        {
            AddKeyword(keywords, meta.GetArrayItem(DcNamespace, "subject", index)?.Value);
        }

        foreach (var keyword in SplitDelimited(ReadValue(meta, PdfNamespace, "Keywords")))
        {
            AddKeyword(keywords, keyword);
        }

        return keywords;
    }

    private static void AddKeyword(List<string> keywords, string? value)
    {
        var normalized = Clean(value);
        if (normalized.Length > 0)
        {
            keywords.Add(normalized);
        }
    }

    /// <summary>Alt text prefers the <c>x-default</c> language, matching how tools present captions.</summary>
    private static string? ReadComment(IXmpMeta meta)
    {
        var localized = Clean(
            meta.GetLocalizedText(DcNamespace, "description", null, DefaultLanguage)?.Value);
        if (localized.Length > 0)
        {
            return localized;
        }

        var userComment = Clean(ReadValue(meta, ExifNamespace, "UserComment"));
        return userComment.Length > 0 ? userComment : null;
    }

    private static IReadOnlyList<string> SplitDelimited(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>
    /// <c>xmp:Rating</c> uses a 0–5 star scale. The Microsoft namespace persists 0–99 (or -1 for rejected),
    /// which the sidecar gatherer converts to stars when it publishes catalog properties.
    /// </summary>
    private static int? ReadRating(IXmpMeta meta)
    {
        var standard = ParseInteger(ReadValue(meta, XmpNamespace, "Rating"));
        if (standard is >= 0)
        {
            return standard;
        }

        var microsoft = ParseInteger(ReadValue(meta, MicrosoftPhotoNamespace, "Rating"));
        return microsoft is >= 0 ? microsoft : null;
    }

    private static string Clean(string? value) =>
        value?.Replace("\0", string.Empty, StringComparison.Ordinal).Trim() ?? string.Empty;

    private static string? NullIfEmpty(string value) => value.Length > 0 ? value : null;

    private static DateTimeOffset? ParseDate(string? value)
    {
        var text = Clean(value);
        return text.Length > 0 &&
               DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal,
                   out var parsed)
            ? parsed
            : null;
    }

    private static int? ParseInteger(string? value) =>
        int.TryParse(Clean(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;

    /// <summary>A missing property or an unrecognized namespace yields no value instead of failing the read.</summary>
    private static string? ReadValue(IXmpMeta meta, string schemaNamespace, string propertyName)
    {
        try
        {
            return meta.GetProperty(schemaNamespace, propertyName)?.Value;
        }
        catch (XmpException)
        {
            return null;
        }
    }
}
