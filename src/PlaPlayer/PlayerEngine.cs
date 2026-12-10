using LibVLCSharp.Shared;
using PlaPlayer.Core;

namespace PlaPlayer;

/// <summary>Mesin putar berbasis VLC (LibVLCSharp) + antrean dari daftar aktif.
/// Lanjut otomatis ke lagu berikutnya saat lagu selesai (mode Campur: urutan daftar).</summary>
public sealed class PlayerEngine : IDisposable
{
    private LibVLC? _vlc;
    private MediaPlayer? _player;

    public List<Song> Queue { get; private set; } = new();
    public int CurrentIndex { get; private set; } = -1;
    public Song? Current => CurrentIndex >= 0 && CurrentIndex < Queue.Count ? Queue[CurrentIndex] : null;

    public event Action? StateChanged;
    public event Action<string>? ErrorOccurred;

    public bool IsPlaying => _player?.IsPlaying ?? false;
    public long LengthMs => _player?.Length ?? -1;
    public long TimeMs => _player?.Time ?? 0;

    public int Volume
    {
        get => _player?.Volume ?? 80;
        set { if (_player != null) _player.Volume = Math.Clamp(value, 0, 100); }
    }

    private static bool _coreReady;

    private void EnsurePlayer()
    {
        if (_player != null) return;
        if (!_coreReady) { LibVLCSharp.Shared.Core.Initialize(); _coreReady = true; }
        _vlc = new LibVLC();
        _player = new MediaPlayer(_vlc);
        _player.EndReached += (_, _) => Next(auto: true);
        _player.EncounteredError += (_, _) =>
            ErrorOccurred?.Invoke("VLC gagal memutar aliran lagu ini.");
    }

    public void SetQueue(IReadOnlyList<Song> songs, int startIndex)
    {
        Queue = songs.ToList();
        CurrentIndex = startIndex;
    }

    /// <summary>Putar lagu pada indeks antrean, mengambil URL audio lewat yt-dlp.</summary>
    public async Task PlayIndexAsync(int index, YtDlpService ytdlp, StreamingQuality quality)
    {
        if (index < 0 || index >= Queue.Count) return;
        CurrentIndex = index;
        var song = Queue[index];
        EnsurePlayer();
        try
        {
            string url = await ytdlp.GetAudioUrlAsync(song, quality);
            var media = new Media(_vlc!, new Uri(url));
            _player!.Play(media);
            StateChanged?.Invoke();
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke("Gagal memutar: " + ex.Message);
        }
    }

    public void TogglePause()
    {
        if (_player == null) return;
        if (_player.IsPlaying) _player.Pause();
        else _player.Play();
        StateChanged?.Invoke();
    }

    public void Seek(long ms)
    {
        if (_player == null || _player.Length <= 0) return;
        _player.Time = Math.Clamp(ms, 0, _player.Length);
    }

    /// <summary>Berikutnya. Pengambilan URL dilakukan pemanggil lewat PlayIndexAsync;
    /// di sini hanya memajukan indeks dan memberi tahu lagu terpilih.</summary>
    public int NextIndex()
    {
        if (Queue.Count == 0) return -1;
        int n = CurrentIndex + 1;
        return n < Queue.Count ? n : -1;
    }

    public int PrevIndex()
    {
        if (Queue.Count == 0) return -1;
        int p = CurrentIndex - 1;
        return p >= 0 ? p : -1;
    }

    private void Next(bool auto)
    {
        // EndReached terpicu dari utas VLC; pemanggil (form) menangani putar
        // berikutnya lewat peristiwa StateChanged setelah indeks dimajukan.
        int n = NextIndex();
        if (n >= 0)
        {
            CurrentIndex = n;
            AutoAdvanceRequested?.Invoke(n);
        }
        StateChanged?.Invoke();
    }

    /// <summary>Diminta form: putar indeks ini (lanjutan otomatis).</summary>
    public event Action<int>? AutoAdvanceRequested;

    public void Dispose()
    {
        _player?.Stop();
        _player?.Dispose();
        _vlc?.Dispose();
    }
}
