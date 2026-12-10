using PlaPlayer.Core;
using Xunit;

namespace PlaPlayer.Tests;

public class NextTrackPickerTests
{
    private static Song S(string id, string channel) =>
        new() { Id = id, Title = "Lagu " + id, Channel = channel };

    private static List<Song> Queue() => new()
    {
        S("1", "Channel A"),
        S("2", "Channel B"),
        S("3", "Channel A"),
        S("4", "Channel C"),
        S("5", "Channel A"),
    };

    private static readonly HashSet<int> None = new();

    // ------------------------------------------------------------ Campur

    [Fact]
    public void Campur_BerikutnyaIkutUrutan()
    {
        var pick = NextTrackPicker.PickNext(Queue(), 1, PlayMode.Campur, None);
        Assert.Equal(2, pick.Index);
        Assert.False(pick.FellBackToCampur);
    }

    [Fact]
    public void Campur_AkhirAntreanHabis()
    {
        var pick = NextTrackPicker.PickNext(Queue(), 4, PlayMode.Campur, None);
        Assert.Equal(-1, pick.Index);
    }

    // -------------------------------------------------- Berdasarkan Channel

    [Fact]
    public void Channel_LompatKeLaguChannelSamaBerikutnya()
    {
        // Dari indeks 0 (Channel A): lewati Channel B di 1, ambil Channel A di 2.
        var pick = NextTrackPicker.PickNext(Queue(), 0, PlayMode.BerdasarkanChannel, None);
        Assert.Equal(2, pick.Index);
        Assert.False(pick.FellBackToCampur);
    }

    [Fact]
    public void Channel_PencocokanTidakPekaHurufBesarKecil()
    {
        var q = new List<Song> { S("1", "musica studios"), S("2", "Lain"), S("3", "Musica Studios") };
        var pick = NextTrackPicker.PickNext(q, 0, PlayMode.BerdasarkanChannel, None);
        Assert.Equal(2, pick.Index);
    }

    [Fact]
    public void Channel_HabisJatuhKeCampurDenganTanda()
    {
        // Indeks 3 (Channel C) tidak punya pasangan; berikutnya urutan = 4.
        var pick = NextTrackPicker.PickNext(Queue(), 3, PlayMode.BerdasarkanChannel, None);
        Assert.Equal(4, pick.Index);
        Assert.True(pick.FellBackToCampur);
    }

    [Fact]
    public void Channel_HabisDiUjungAntreanHabisDenganTanda()
    {
        // Indeks 4 (Channel A) adalah lagu terakhir; tidak ada berikutnya sama sekali.
        var pick = NextTrackPicker.PickNext(Queue(), 4, PlayMode.BerdasarkanChannel, None);
        Assert.Equal(-1, pick.Index);
        Assert.True(pick.FellBackToCampur);
    }

    // -------------------------------------------------------------- Acak

    [Fact]
    public void Acak_TidakMengulangSampaiSemuaHabis()
    {
        var q = Queue();
        var rng = new Random(42);
        var played = new HashSet<int> { 0 };
        var seen = new List<int> { 0 };
        for (int step = 0; step < q.Count - 1; step++)
        {
            var pick = NextTrackPicker.PickNext(q, seen[^1], PlayMode.Acak, played, rng);
            Assert.True(pick.Index >= 0, "Antrean acak habis sebelum semua lagu diputar");
            Assert.DoesNotContain(pick.Index, seen);
            played.Add(pick.Index);
            seen.Add(pick.Index);
        }
        Assert.Equal(q.Count, seen.Distinct().Count());
        var habis = NextTrackPicker.PickNext(q, seen[^1], PlayMode.Acak, played, rng);
        Assert.Equal(-1, habis.Index);
    }

    [Fact]
    public void Acak_SemuaSudahDiputarHabis()
    {
        var played = new HashSet<int> { 0, 1, 2, 3, 4 };
        var pick = NextTrackPicker.PickNext(Queue(), 2, PlayMode.Acak, played, new Random(1));
        Assert.Equal(-1, pick.Index);
    }

    [Fact]
    public void Acak_HanyaSatuSisaItuYangDipilih()
    {
        var played = new HashSet<int> { 0, 1, 2, 4 };
        var pick = NextTrackPicker.PickNext(Queue(), 0, PlayMode.Acak, played, new Random(7));
        Assert.Equal(3, pick.Index);
    }

    // ------------------------------------------------------------ umum

    [Fact]
    public void AntreanKosongAtauIndeksTidakSahHabis()
    {
        Assert.Equal(-1, NextTrackPicker.PickNext(new List<Song>(), 0, PlayMode.Campur, None).Index);
        Assert.Equal(-1, NextTrackPicker.PickNext(Queue(), -1, PlayMode.Acak, None).Index);
        Assert.Equal(-1, NextTrackPicker.PickNext(Queue(), 99, PlayMode.BerdasarkanChannel, None).Index);
    }

    [Fact]
    public void NamaMode_BolakBalikKonsisten()
    {
        foreach (var mode in new[] { PlayMode.Campur, PlayMode.BerdasarkanChannel, PlayMode.Acak })
            Assert.Equal(mode, NextTrackPicker.FromDisplayName(NextTrackPicker.ToDisplayName(mode)));
        Assert.Equal(PlayMode.Campur, NextTrackPicker.FromDisplayName("tidak dikenal"));
        Assert.Equal(PlayMode.Campur, NextTrackPicker.FromDisplayName(null));
    }

    [Fact]
    public void Pengaturan_ModeTersimpanDanTerbaca()
    {
        var s = new AppSettings { PlayModeName = "Berdasarkan Channel" };
        Assert.Equal(PlayMode.BerdasarkanChannel, s.PlayMode);
        var bawaan = new AppSettings();
        Assert.Equal(PlayMode.Campur, bawaan.PlayMode);
    }
}
