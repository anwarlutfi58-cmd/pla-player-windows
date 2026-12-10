using System.Text.Json;

namespace PlaPlayer.Core;

public enum StreamingQuality
{
    Rendah,
    Menengah,
    Tinggi
}

/// <summary>Satu format audio dari JSON info video yt-dlp.</summary>
public sealed class AudioFormatInfo
{
    public string FormatId { get; set; } = "";
    public string Ext { get; set; } = "";
    /// <summary>Bitrate audio (kbps). 0 bila yt-dlp tidak melaporkannya.</summary>
    public double Abr { get; set; }
    public string Url { get; set; } = "";
}

/// <summary>Mengurai daftar format audio dari `yt-dlp -J &lt;url video&gt;`.</summary>
public static class VideoInfoParser
{
    public static List<AudioFormatInfo> ParseAudioFormats(string json)
    {
        var list = new List<AudioFormatInfo>();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("formats", out var formats) ||
            formats.ValueKind != JsonValueKind.Array)
            return list;

        foreach (var f in formats.EnumerateArray())
        {
            string acodec = YtDlpSearchParser.GetString(f, "acodec");
            string vcodec = YtDlpSearchParser.GetString(f, "vcodec");
            string url = YtDlpSearchParser.GetString(f, "url");
            if (url.Length == 0) continue;
            if (acodec.Length == 0 || acodec == "none") continue;
            if (vcodec.Length != 0 && vcodec != "none") continue; // audio saja

            double abr = 0;
            if (f.TryGetProperty("abr", out var a) && a.ValueKind == JsonValueKind.Number)
                abr = a.GetDouble();

            list.Add(new AudioFormatInfo
            {
                FormatId = YtDlpSearchParser.GetString(f, "format_id"),
                Ext = YtDlpSearchParser.GetString(f, "ext"),
                Abr = abr,
                Url = url
            });
        }
        return list;
    }
}

/// <summary>Kebijakan pemilihan format audio menurut Kualitas Streaming.
/// Murni, dites unit. Rendah = bitrate terendah (target sekitar 48 kbps),
/// Menengah = terdekat ke 112 kbps (rentang 96-128), Tinggi = terbaik.</summary>
public static class QualityPolicy
{
    public static AudioFormatInfo? Pick(IReadOnlyList<AudioFormatInfo> formats, StreamingQuality quality)
    {
        if (formats.Count == 0) return null;
        if (formats.Count == 1) return formats[0];

        // Format tanpa laporan abr diperlakukan sebagai tidak diketahui:
        // untuk Rendah mereka dihindari, untuk Tinggi dianggap besar.
        double Eff(AudioFormatInfo f) => f.Abr > 0 ? f.Abr : double.MaxValue;

        return quality switch
        {
            StreamingQuality.Rendah => formats
                .OrderBy(f => f.Abr > 0 ? f.Abr : double.MaxValue)
                .First(),
            StreamingQuality.Menengah => formats
                .OrderBy(f => Math.Abs((f.Abr > 0 ? f.Abr : 160) - 112))
                .ThenByDescending(f => f.Abr)
                .First(),
            _ => formats
                .OrderByDescending(Eff)
                .First(),
        };
    }

    public static string DisplayName(StreamingQuality q) => q switch
    {
        StreamingQuality.Rendah => "Rendah",
        StreamingQuality.Menengah => "Menengah",
        _ => "Tinggi"
    };

    public static StreamingQuality FromDisplayName(string? name) => name switch
    {
        "Rendah" => StreamingQuality.Rendah,
        "Tinggi" => StreamingQuality.Tinggi,
        _ => StreamingQuality.Menengah
    };
}
