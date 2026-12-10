using System.Text.Json;

namespace PlaPlayer.Core;

/// <summary>Mengurai JSON hasil `yt-dlp --flat-playlist -J "ytsearch20:..."`.
/// Murni dan bisa dites tanpa jaringan.</summary>
public static class YtDlpSearchParser
{
    public static List<Song> ParseSearchJson(string json)
    {
        var songs = new List<Song>();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("entries", out var entries) ||
            entries.ValueKind != JsonValueKind.Array)
            return songs;

        foreach (var e in entries.EnumerateArray())
        {
            string id = GetString(e, "id");
            string title = GetString(e, "title");
            if (id.Length == 0 || title.Length == 0) continue;

            string channel = GetString(e, "channel");
            if (channel.Length == 0) channel = GetString(e, "uploader");
            if (channel.Length == 0) channel = "Tidak diketahui";

            long duration = 0;
            if (e.TryGetProperty("duration", out var d) && d.ValueKind == JsonValueKind.Number)
                duration = (long)d.GetDouble();

            songs.Add(new Song
            {
                Id = id,
                Title = title,
                Channel = channel,
                DurationSeconds = duration
            });
        }
        return songs;
    }

    internal static string GetString(JsonElement el, string name) =>
        el.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? ""
            : "";
}
