using PlaPlayer.Core;
using Xunit;

namespace PlaPlayer.Tests;

public class PolicyTests
{
    private static List<AudioFormatInfo> Formats() => new()
    {
        new() { FormatId = "48k", Abr = 48, Url = "https://x/48" },
        new() { FormatId = "96k", Abr = 96, Url = "https://x/96" },
        new() { FormatId = "128k", Abr = 128, Url = "https://x/128" },
        new() { FormatId = "256k", Abr = 256, Url = "https://x/256" },
    };

    [Fact]
    public void Kualitas_RendahPilihBitrateTerendah()
    {
        var picked = QualityPolicy.Pick(Formats(), StreamingQuality.Rendah);
        Assert.Equal("48k", picked!.FormatId);
    }

    [Fact]
    public void Kualitas_MenengahPilihSekitar112Kbps()
    {
        var picked = QualityPolicy.Pick(Formats(), StreamingQuality.Menengah);
        Assert.Equal("128k", picked!.FormatId); // terdekat ke 112 dalam rentang 96-128
    }

    [Fact]
    public void Kualitas_TinggiPilihTerbaik()
    {
        var picked = QualityPolicy.Pick(Formats(), StreamingQuality.Tinggi);
        Assert.Equal("256k", picked!.FormatId);
    }

    [Fact]
    public void Kualitas_SatuFormatDipakaiSemuaTingkat()
    {
        var one = new List<AudioFormatInfo> { new() { FormatId = "satu", Abr = 70, Url = "https://x/1" } };
        Assert.Equal("satu", QualityPolicy.Pick(one, StreamingQuality.Rendah)!.FormatId);
        Assert.Equal("satu", QualityPolicy.Pick(one, StreamingQuality.Tinggi)!.FormatId);
        Assert.Null(QualityPolicy.Pick(new List<AudioFormatInfo>(), StreamingQuality.Tinggi));
    }

    [Fact]
    public void Ranker_ChannelCocokNaikKeAtas()
    {
        var songs = new List<Song>
        {
            new() { Id = "1", Title = "Lagu Orang Lain", Channel = "Musica Studios" },
            new() { Id = "2", Title = "Lagu Lutfi", Channel = "Lutfi anwar" },
            new() { Id = "3", Title = "Lagu Lutfi 2", Channel = "Lutfi anwar" },
        };
        var ranked = SearchRanker.Rank(songs, "lutfi anwar");
        Assert.Equal("2", ranked[0].Id);
        Assert.Equal("3", ranked[1].Id);
        Assert.Equal("1", ranked[2].Id);
    }

    [Fact]
    public void Ranker_TidakCocokUrutanTetap()
    {
        var songs = new List<Song>
        {
            new() { Id = "1", Title = "A", Channel = "X" },
            new() { Id = "2", Title = "B", Channel = "Y" },
        };
        var ranked = SearchRanker.Rank(songs, "separuh aku");
        Assert.Equal("1", ranked[0].Id);
        Assert.Equal("2", ranked[1].Id);
    }
}
