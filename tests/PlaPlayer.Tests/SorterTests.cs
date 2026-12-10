using PlaPlayer.Core;
using Xunit;

namespace PlaPlayer.Tests;

public class SorterTests
{
    private static List<Song> Sample() => new()
    {
        new() { Id = "b", Title = "Beta", AddedAt = new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero) },
        new() { Id = "a", Title = "alfa", AddedAt = new DateTimeOffset(2026, 1, 3, 0, 0, 0, TimeSpan.Zero) },
        new() { Id = "c", Title = "Citra", AddedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) },
    };

    [Fact]
    public void Urut_PertamaDitambahkan()
    {
        var sorted = PlaylistSorter.Sort(Sample(), PlaylistSortMode.PertamaDitambahkan);
        Assert.Equal(new[] { "c", "b", "a" }, sorted.Select(s => s.Id).ToArray());
    }

    [Fact]
    public void Urut_TerakhirDitambahkan()
    {
        var sorted = PlaylistSorter.Sort(Sample(), PlaylistSortMode.TerakhirDitambahkan);
        Assert.Equal(new[] { "a", "b", "c" }, sorted.Select(s => s.Id).ToArray());
    }

    [Fact]
    public void Urut_NamaAZTidakPekaHuruf()
    {
        var sorted = PlaylistSorter.Sort(Sample(), PlaylistSortMode.Nama);
        Assert.Equal(new[] { "a", "b", "c" }, sorted.Select(s => s.Id).ToArray());
    }

    [Fact]
    public void Pengaturan_BolakBalikNamaTampilan()
    {
        Assert.Equal(StreamingQuality.Menengah, QualityPolicy.FromDisplayName("Menengah"));
        Assert.Equal(StreamingQuality.Rendah, QualityPolicy.FromDisplayName("Rendah"));
        Assert.Equal(PlaylistSortMode.Nama, PlaylistSorter.FromDisplayName("Nama"));
        var s = new AppSettings();
        Assert.Equal(1.0f, s.FontScale);
        s.TextSizeName = "Besar";
        Assert.Equal(1.25f, s.FontScale);
    }
}
