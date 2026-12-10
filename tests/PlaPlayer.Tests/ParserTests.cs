using PlaPlayer.Core;
using Xunit;

namespace PlaPlayer.Tests;

public class ParserTests
{
    private const string SearchJson = """
    {
      "entries": [
        {"id": "aaa111", "title": "Separuh Aku", "channel": "NOAH", "duration": 267},
        {"id": "bbb222", "title": "Lagu Kedua", "uploader": "Channel B", "duration": 3725},
        {"id": "", "title": "Tanpa ID", "channel": "X", "duration": 10},
        {"id": "ccc333", "title": "Tanpa Durasi", "channel": "Channel C"}
      ]
    }
    """;

    [Fact]
    public void ParseSearch_MengambilJudulChannelDurasi()
    {
        var songs = YtDlpSearchParser.ParseSearchJson(SearchJson);
        Assert.Equal(3, songs.Count); // entri tanpa ID dibuang
        Assert.Equal("Separuh Aku", songs[0].Title);
        Assert.Equal("NOAH", songs[0].Channel);
        Assert.Equal(267, songs[0].DurationSeconds);
        Assert.Equal("Channel B", songs[1].Channel); // fallback ke uploader
        Assert.Equal("1:02:05", Song.FormatDuration(songs[1].DurationSeconds));
        Assert.Equal("Separuh Aku, oleh NOAH, durasi 4:27", songs[0].DisplayText);
    }

    private const string VideoJson = """
    {
      "formats": [
        {"format_id": "v1", "ext": "mp4", "acodec": "mp4a", "vcodec": "avc1", "abr": 128, "url": "https://x/v"},
        {"format_id": "139", "ext": "m4a", "acodec": "mp4a", "vcodec": "none", "abr": 48, "url": "https://x/139"},
        {"format_id": "140", "ext": "m4a", "acodec": "mp4a", "vcodec": "none", "abr": 128, "url": "https://x/140"},
        {"format_id": "251", "ext": "webm", "acodec": "opus", "vcodec": "none", "abr": 160, "url": "https://x/251"},
        {"format_id": "599", "ext": "m4a", "acodec": "mp4a", "vcodec": "none", "abr": 32, "url": ""}
      ]
    }
    """;

    [Fact]
    public void ParseAudioFormats_HanyaAudioBerUrl()
    {
        var formats = VideoInfoParser.ParseAudioFormats(VideoJson);
        Assert.Equal(3, formats.Count); // video campuran & tanpa URL dibuang
        Assert.Contains(formats, f => f.FormatId == "251" && f.Ext == "webm");
    }
}
