namespace PlaPlayer.Core;

/// <summary>Satu lagu/video YouTube. DisplayText adalah satu pengumuman utuh
/// yang dibacakan NVDA sebagai satu item daftar.</summary>
public sealed class Song
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Channel { get; set; } = "";
    public long DurationSeconds { get; set; }
    /// <summary>Waktu ditambahkan ke Playlist (untuk urutan Pertama/Terakhir ditambahkan).</summary>
    public DateTimeOffset AddedAt { get; set; }

    public string WatchUrl => "https://www.youtube.com/watch?v=" + Id;

    public string DisplayText =>
        $"{Title}, oleh {Channel}, durasi {FormatDuration(DurationSeconds)}";

    public static string FormatDuration(long totalSeconds)
    {
        if (totalSeconds < 0) return "0:00";
        long h = totalSeconds / 3600;
        long m = (totalSeconds % 3600) / 60;
        long s = totalSeconds % 60;
        return h > 0 ? $"{h}:{m:00}:{s:00}" : $"{m}:{s:00}";
    }
}
