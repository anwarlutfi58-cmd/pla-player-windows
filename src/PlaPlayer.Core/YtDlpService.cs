using System.Diagnostics;

namespace PlaPlayer.Core;

/// <summary>Jembatan ke yt-dlp.exe yang terbundel di samping aplikasi.
/// Semua fungsi YouTube (cari, ambil aliran audio, unduh) lewat sini.</summary>
public sealed class YtDlpService
{
    private readonly string _exePath;

    public YtDlpService(string exePath) => _exePath = exePath;

    /// <summary>yt-dlp dicari di samping berkas aplikasi yang berjalan.</summary>
    public static YtDlpService Bundled() =>
        new(Path.Combine(AppContext.BaseDirectory, "yt-dlp.exe"));

    public bool Exists => File.Exists(_exePath);

    public async Task<string> RunAsync(IEnumerable<string> args, CancellationToken ct = default)
    {
        var psi = new ProcessStartInfo
        {
            FileName = _exePath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var a in args) psi.ArgumentList.Add(a);

        using var proc = new Process { StartInfo = psi };
        proc.Start();
        string stdout = await proc.StandardOutput.ReadToEndAsync(ct);
        await proc.WaitForExitAsync(ct);
        if (proc.ExitCode != 0)
        {
            string stderr = await proc.StandardError.ReadToEndAsync(ct);
            throw new InvalidOperationException(
                "yt-dlp gagal (kode " + proc.ExitCode + "). " +
                stderr.Split('\n').FirstOrDefault(l => l.Contains("ERROR"))?.Trim());
        }
        return stdout;
    }

    public async Task<string> VersionAsync() =>
        (await RunAsync(new[] { "--version" })).Trim();

    /// <summary>Cari lagu: ytsearch20 lewat yt-dlp, lalu peringkat channel cerdas.</summary>
    public async Task<List<Song>> SearchAsync(string query, CancellationToken ct = default)
    {
        string json = await RunAsync(new[]
        {
            "--flat-playlist", "-J", "--no-warnings", "--no-playlist-reverse",
            "ytsearch20:" + query
        }, ct);
        var songs = YtDlpSearchParser.ParseSearchJson(json);
        return SearchRanker.Rank(songs, query);
    }

    /// <summary>Ambil URL aliran audio langsung menurut kualitas terpilih.</summary>
    public async Task<string> GetAudioUrlAsync(Song song, StreamingQuality quality, CancellationToken ct = default)
    {
        string json = await RunAsync(new[]
        {
            "-J", "--no-warnings", song.WatchUrl
        }, ct);
        var formats = VideoInfoParser.ParseAudioFormats(json);
        var picked = QualityPolicy.Pick(formats, quality)
            ?? throw new InvalidOperationException("Aliran audio tidak ditemukan untuk lagu ini.");
        return picked.Url;
    }

    /// <summary>Unduh lagu sebagai berkas MP3 (kualitas audio terbaik,
    /// dikonversi oleh ffmpeg.exe yang terbundel di samping aplikasi)
    /// ke folder tujuan.</summary>
    public async Task DownloadAudioAsync(Song song, string folder, CancellationToken ct = default)
    {
        Directory.CreateDirectory(folder);
        await RunAsync(new[]
        {
            "-f", "bestaudio/best", "--no-warnings", "--no-playlist",
            "-x", "--audio-format", "mp3", "--audio-quality", "0",
            "--ffmpeg-location", AppContext.BaseDirectory,
            "-o", Path.Combine(folder, "%(title)s.%(ext)s"),
            song.WatchUrl
        }, ct);
    }

    /// <summary>Perbarui yt-dlp sendiri (yt-dlp -U). Mengembalikan keluaran teksnya.</summary>
    public async Task<string> SelfUpdateAsync(CancellationToken ct = default) =>
        await RunAsync(new[] { "-U" }, ct);
}
