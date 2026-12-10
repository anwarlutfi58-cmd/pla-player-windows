namespace PlaPlayer.Core;

/// <summary>Mode lanjut putar, sama seperti versi Android.</summary>
public enum PlayMode
{
    /// <summary>Ikuti urutan antrean apa adanya.</summary>
    Campur,
    /// <summary>Lagu berikutnya dari channel yang sama; bila habis, kembali Campur.</summary>
    BerdasarkanChannel,
    /// <summary>Acak tanpa pengulangan sampai antrean habis.</summary>
    Acak
}

/// <summary>Hasil pemilihan lagu berikutnya. Index -1 berarti antrean habis.
/// FellBackToCampur true bila mode Berdasarkan Channel kehabisan lagu
/// sechannel sehingga pemilihan jatuh ke urutan Campur (pemanggil wajib
/// menyampaikan ini sebagai status yang jujur ke pengguna).</summary>
public sealed record NextPick(int Index, bool FellBackToCampur);

/// <summary>Logika murni memilih lagu berikutnya menurut mode lanjut putar.
/// playedIndices = indeks-indeks antrean yang sudah diputar pada putaran
/// antrean ini (termasuk lagu yang sedang berbunyi); dipakai mode Acak
/// supaya tidak ada pengulangan sebelum semua lagu sempat diputar.</summary>
public static class NextTrackPicker
{
    public static readonly string[] DisplayNames = { "Campur", "Berdasarkan Channel", "Acak" };

    public static PlayMode FromDisplayName(string? name) => name switch
    {
        "Berdasarkan Channel" => PlayMode.BerdasarkanChannel,
        "Acak" => PlayMode.Acak,
        _ => PlayMode.Campur
    };

    public static string ToDisplayName(PlayMode mode) => mode switch
    {
        PlayMode.BerdasarkanChannel => "Berdasarkan Channel",
        PlayMode.Acak => "Acak",
        _ => "Campur"
    };

    public static NextPick PickNext(
        IReadOnlyList<Song> queue,
        int currentIndex,
        PlayMode mode,
        IReadOnlySet<int> playedIndices,
        Random? rng = null)
    {
        if (queue.Count == 0 || currentIndex < 0 || currentIndex >= queue.Count)
            return new NextPick(-1, false);

        switch (mode)
        {
            case PlayMode.BerdasarkanChannel:
            {
                string channel = queue[currentIndex].Channel ?? "";
                for (int i = currentIndex + 1; i < queue.Count; i++)
                {
                    if (string.Equals(queue[i].Channel, channel, StringComparison.OrdinalIgnoreCase))
                        return new NextPick(i, false);
                }
                // Tidak ada lagi lagu dari channel yang sama: jatuh ke Campur
                // (lagu urutan berikutnya), dengan tanda supaya pemanggil
                // bisa mengumumkan peralihan mode ini secara jujur.
                int campur = currentIndex + 1;
                return campur < queue.Count
                    ? new NextPick(campur, true)
                    : new NextPick(-1, true);
            }
            case PlayMode.Acak:
            {
                var remaining = new List<int>();
                for (int i = 0; i < queue.Count; i++)
                    if (!playedIndices.Contains(i))
                        remaining.Add(i);
                if (remaining.Count == 0)
                    return new NextPick(-1, false);
                rng ??= Random.Shared;
                return new NextPick(remaining[rng.Next(remaining.Count)], false);
            }
            default: // Campur
            {
                int n = currentIndex + 1;
                return new NextPick(n < queue.Count ? n : -1, false);
            }
        }
    }
}
