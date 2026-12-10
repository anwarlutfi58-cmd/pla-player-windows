using PlaPlayer.Core;

namespace PlaPlayer;

/// <summary>Jendela utama PLA Player Windows. Semua kontrol adalah kontrol
/// Windows standar (TextBox, Button, ListBox, TrackBar, ComboBox) supaya
/// dibaca dengan benar oleh NVDA. Satu item daftar = satu pengumuman utuh.</summary>
public sealed class MainForm : Form
{
    private enum ViewMode { Results, History, Playlist }

    private readonly AppSettings _settings;
    private readonly YtDlpService _ytdlp = YtDlpService.Bundled();
    private readonly PlayerEngine _engine = new();

    private List<Song> _results = new();
    private List<Song> _history;
    private List<Song> _playlist;
    private ViewMode _mode = ViewMode.Results;

    private readonly TextBox _searchBox = new();
    private readonly Button _searchButton = new();
    private readonly Button _viewResultsButton = new();
    private readonly Button _viewHistoryButton = new();
    private readonly Button _viewPlaylistButton = new();
    private readonly Label _sortLabel = new();
    private readonly ComboBox _sortCombo = new();
    private readonly ListBox _list = new();
    private readonly Label _nowPlayingLabel = new();
    private readonly Label _statusLabel = new();
    private readonly Button _playButton = new();
    private readonly Button _pauseButton = new();
    private readonly Button _prevButton = new();
    private readonly Button _nextButton = new();
    private readonly Button _playAllButton = new();
    private readonly TrackBar _seekBar = new();
    private readonly TrackBar _volumeBar = new();
    private readonly Button _savePlaylistButton = new();
    private readonly Button _removePlaylistButton = new();
    private readonly Button _downloadButton = new();
    private readonly Button _settingsButton = new();
    private readonly Label _modeLabel = new();
    private readonly ListBox _modeList = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 500 };

    public MainForm()
    {
        _settings = JsonFileStore.Load<AppSettings>(AppPaths.SettingsPath);
        _history = JsonFileStore.Load<List<Song>>(AppPaths.HistoryPath);
        _playlist = JsonFileStore.Load<List<Song>>(AppPaths.PlaylistPath);

        Text = "PLA Player";
        Width = 900;
        Height = 716;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        _engine.Mode = _settings.PlayMode;

        BuildControls();
        ApplyAppearance();
        ShowCurrentView();

        _engine.StateChanged += () => BeginInvoke(UpdateTransportLabels);
        _engine.ErrorOccurred += msg => BeginInvoke(() => SetStatus(msg));
        _engine.NoticeOccurred += msg => BeginInvoke(() => SetStatus(msg));
        _engine.AutoAdvanceRequested += idx => BeginInvoke(async () => await PlayQueueIndexAsync(idx));
        _timer.Tick += (_, _) => UpdateSeek();
        _timer.Start();
        FormClosed += (_, _) => { _engine.Dispose(); SaveAll(); };
    }

    private void BuildControls()
    {
        _searchBox.SetBounds(12, 12, 560, 27);
        _searchBox.AccessibleName = "Kotak pencarian lagu";
        _searchBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _ = DoSearchAsync(); }
        };
        Controls.Add(_searchBox);

        _searchButton.Text = "Cari Lagu";
        _searchButton.AccessibleName = "Tombol Cari Lagu";
        _searchButton.SetBounds(584, 10, 130, 30);
        _searchButton.Click += async (_, _) => await DoSearchAsync();
        Controls.Add(_searchButton);

        _settingsButton.Text = "Pengaturan";
        _settingsButton.AccessibleName = "Tombol Pengaturan";
        _settingsButton.SetBounds(726, 10, 130, 30);
        _settingsButton.Click += (_, _) =>
        {
            using var dlg = new SettingsForm(_settings, _ytdlp);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                JsonFileStore.Save(AppPaths.SettingsPath, _settings);
                _engine.Mode = _settings.PlayMode;
                _modeList.SelectedItem = _settings.PlayModeName;
                ApplyAppearance();
                SetStatus("Pengaturan disimpan.");
            }
        };
        Controls.Add(_settingsButton);

        _viewResultsButton.Text = "Hasil Pencarian";
        _viewResultsButton.AccessibleName = "Tombol tampilkan hasil pencarian";
        _viewResultsButton.SetBounds(12, 52, 160, 30);
        _viewResultsButton.Click += (_, _) => { _mode = ViewMode.Results; ShowCurrentView(); };
        Controls.Add(_viewResultsButton);

        _viewHistoryButton.Text = "Riwayat Putar";
        _viewHistoryButton.AccessibleName = "Tombol tampilkan riwayat putar";
        _viewHistoryButton.SetBounds(184, 52, 160, 30);
        _viewHistoryButton.Click += (_, _) => { _mode = ViewMode.History; ShowCurrentView(); };
        Controls.Add(_viewHistoryButton);

        _viewPlaylistButton.Text = "Playlist";
        _viewPlaylistButton.AccessibleName = "Tombol tampilkan playlist";
        _viewPlaylistButton.SetBounds(356, 52, 160, 30);
        _viewPlaylistButton.Click += (_, _) => { _mode = ViewMode.Playlist; ShowCurrentView(); };
        Controls.Add(_viewPlaylistButton);

        _sortLabel.Text = "Urutan Playlist:";
        _sortLabel.AccessibleName = "Label urutan playlist";
        _sortLabel.SetBounds(528, 57, 110, 23);
        Controls.Add(_sortLabel);

        _sortCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _sortCombo.AccessibleName = "Pilihan urutan playlist";
        _sortCombo.SetBounds(640, 52, 216, 27);
        _sortCombo.Items.AddRange(new object[] { "Pertama ditambahkan", "Terakhir ditambahkan", "Nama" });
        _sortCombo.SelectedItem = _settings.PlaylistSortName;
        _sortCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_sortCombo.SelectedItem is string s)
            {
                _settings.PlaylistSortName = s;
                JsonFileStore.Save(AppPaths.SettingsPath, _settings);
                if (_mode == ViewMode.Playlist) ShowCurrentView();
            }
        };
        Controls.Add(_sortCombo);

        _list.AccessibleName = "Daftar lagu";
        _list.SetBounds(12, 94, 844, 300);
        _list.DoubleClick += async (_, _) => await PlaySelectedAsync();
        _list.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await PlaySelectedAsync(); }
        };
        Controls.Add(_list);

        _nowPlayingLabel.Text = "Belum ada lagu yang diputar.";
        _nowPlayingLabel.AccessibleName = "Lagu yang sedang diputar";
        _nowPlayingLabel.SetBounds(12, 402, 844, 23);
        Controls.Add(_nowPlayingLabel);

        _seekBar.AccessibleName = "Posisi lagu";
        _seekBar.SetBounds(12, 428, 844, 45);
        _seekBar.Minimum = 0;
        _seekBar.Maximum = 1000;
        _seekBar.TickFrequency = 100;
        _seekBar.MouseUp += (_, _) => SeekFromBar();
        _seekBar.KeyUp += (_, _) => SeekFromBar();
        Controls.Add(_seekBar);

        int y = 478;
        _playButton.Text = "Putar";
        _playButton.AccessibleName = "Tombol Putar lagu terpilih";
        _playButton.SetBounds(12, y, 110, 32);
        _playButton.Click += async (_, _) => await PlaySelectedAsync();
        Controls.Add(_playButton);

        _pauseButton.Text = "Jeda";
        _pauseButton.AccessibleName = "Tombol Jeda atau Lanjut";
        _pauseButton.SetBounds(134, y, 110, 32);
        _pauseButton.Click += (_, _) => { _engine.TogglePause(); UpdateTransportLabels(); };
        Controls.Add(_pauseButton);

        _prevButton.Text = "Sebelumnya";
        _prevButton.AccessibleName = "Tombol lagu Sebelumnya";
        _prevButton.SetBounds(256, y, 110, 32);
        _prevButton.Click += async (_, _) => { int i = _engine.PrevIndex(); if (i >= 0) await PlayQueueIndexAsync(i); };
        Controls.Add(_prevButton);

        _nextButton.Text = "Berikutnya";
        _nextButton.AccessibleName = "Tombol lagu Berikutnya";
        _nextButton.SetBounds(378, y, 110, 32);
        _nextButton.Click += async (_, _) => await PlayNextAsync();
        Controls.Add(_nextButton);

        _playAllButton.Text = "Putar Semua";
        _playAllButton.AccessibleName = "Tombol Putar Semua isi playlist";
        _playAllButton.SetBounds(500, y, 130, 32);
        _playAllButton.Click += async (_, _) =>
        {
            var songs = SortedPlaylist();
            if (songs.Count == 0) { SetStatus("Playlist masih kosong."); return; }
            _engine.SetQueue(songs, 0);
            await PlayQueueIndexAsync(0);
        };
        Controls.Add(_playAllButton);

        var volumeLabel = new Label { Text = "Volume:", AccessibleName = "Label volume" };
        volumeLabel.SetBounds(642, y + 5, 60, 23);
        Controls.Add(volumeLabel);

        _volumeBar.AccessibleName = "Volume";
        _volumeBar.SetBounds(700, y, 156, 45);
        _volumeBar.Minimum = 0;
        _volumeBar.Maximum = 100;
        _volumeBar.Value = 80;
        _volumeBar.TickFrequency = 10;
        _volumeBar.ValueChanged += (_, _) => _engine.Volume = _volumeBar.Value;
        Controls.Add(_volumeBar);

        _savePlaylistButton.Text = "Simpan ke Playlist";
        _savePlaylistButton.AccessibleName = "Tombol Simpan lagu terpilih ke Playlist";
        _savePlaylistButton.SetBounds(12, 522, 180, 32);
        _savePlaylistButton.Click += (_, _) =>
        {
            var song = SelectedSong();
            if (song == null) { SetStatus("Pilih dulu lagu di daftar."); return; }
            if (_playlist.Any(s => s.Id == song.Id)) { SetStatus("Lagu itu sudah ada di Playlist."); return; }
            var copy = new Song
            {
                Id = song.Id, Title = song.Title, Channel = song.Channel,
                DurationSeconds = song.DurationSeconds, AddedAt = DateTimeOffset.Now
            };
            _playlist.Add(copy);
            JsonFileStore.Save(AppPaths.PlaylistPath, _playlist);
            SetStatus("Disimpan ke Playlist: " + song.Title);
        };
        Controls.Add(_savePlaylistButton);

        _removePlaylistButton.Text = "Hapus dari Playlist";
        _removePlaylistButton.AccessibleName = "Tombol Hapus lagu terpilih dari Playlist";
        _removePlaylistButton.SetBounds(204, 522, 180, 32);
        _removePlaylistButton.Click += (_, _) =>
        {
            if (_mode != ViewMode.Playlist) { SetStatus("Buka tampilan Playlist dulu untuk menghapus."); return; }
            var song = SelectedSong();
            if (song == null) return;
            _playlist.RemoveAll(s => s.Id == song.Id);
            JsonFileStore.Save(AppPaths.PlaylistPath, _playlist);
            ShowCurrentView();
            SetStatus("Dihapus dari Playlist: " + song.Title);
        };
        Controls.Add(_removePlaylistButton);

        _downloadButton.Text = "Unduh Audio MP3";
        _downloadButton.AccessibleName = "Tombol Unduh Audio lagu terpilih sebagai MP3";
        _downloadButton.SetBounds(396, 522, 150, 32);
        _downloadButton.Click += async (_, _) => await DownloadSelectedAsync();
        Controls.Add(_downloadButton);

        _modeLabel.Text = "Mode Lanjut Putar:";
        _modeLabel.AccessibleName = "Label mode lanjut putar";
        _modeLabel.SetBounds(12, 562, 200, 23);
        Controls.Add(_modeLabel);

        // Daftar vertikal, satu mode per baris, supaya ramah NVDA.
        _modeList.AccessibleName = "Pilihan mode lanjut putar";
        _modeList.SetBounds(12, 588, 360, 58);
        _modeList.Items.AddRange(NextTrackPicker.DisplayNames);
        _modeList.SelectedItem = _settings.PlayModeName;
        _modeList.SelectedIndexChanged += (_, _) =>
        {
            if (_modeList.SelectedItem is string m)
            {
                _settings.PlayModeName = m;
                _engine.Mode = _settings.PlayMode;
                JsonFileStore.Save(AppPaths.SettingsPath, _settings);
                SetStatus("Mode lanjut putar: " + m + ".");
            }
        };
        Controls.Add(_modeList);

        _statusLabel.Text = "Siap. Ketik judul lagu lalu tekan tombol Cari Lagu.";
        _statusLabel.AccessibleName = "Status aplikasi";
        _statusLabel.SetBounds(12, 656, 844, 23);
        Controls.Add(_statusLabel);
    }

    // ------------------------------------------------------------ tampilan

    private List<Song> CurrentSongs() => _mode switch
    {
        ViewMode.History => _history,
        ViewMode.Playlist => SortedPlaylist(),
        _ => _results
    };

    private List<Song> SortedPlaylist() => PlaylistSorter.Sort(_playlist, _settings.PlaylistSort);

    private void ShowCurrentView()
    {
        var songs = CurrentSongs();
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var s in songs) _list.Items.Add(s.DisplayText);
        _list.EndUpdate();
        if (_list.Items.Count > 0) _list.SelectedIndex = 0;

        string modeName = _mode switch
        {
            ViewMode.History => "Riwayat Putar",
            ViewMode.Playlist => "Playlist",
            _ => "Hasil Pencarian"
        };
        _list.AccessibleName = "Daftar lagu, tampilan " + modeName;
        SetStatus(songs.Count == 0
            ? modeName + " masih kosong."
            : modeName + ": " + songs.Count + " lagu.");
    }

    private Song? SelectedSong()
    {
        var songs = CurrentSongs();
        int i = _list.SelectedIndex;
        return i >= 0 && i < songs.Count ? songs[i] : null;
    }

    // ------------------------------------------------------------ tindakan

    private async Task DoSearchAsync()
    {
        string query = _searchBox.Text.Trim();
        if (query.Length == 0) { SetStatus("Ketik dulu judul lagu yang mau dicari."); return; }
        if (!_ytdlp.Exists) { SetStatus("yt-dlp.exe tidak ditemukan di samping aplikasi. Paket aplikasi tidak lengkap."); return; }
        SetStatus("Mencari lagu: " + query);
        _searchButton.Enabled = false;
        try
        {
            _results = await _ytdlp.SearchAsync(query);
            _mode = ViewMode.Results;
            ShowCurrentView();
        }
        catch (Exception ex)
        {
            SetStatus("Pencarian gagal. " + ex.Message);
        }
        finally { _searchButton.Enabled = true; }
    }

    private async Task PlaySelectedAsync()
    {
        var songs = CurrentSongs();
        int i = _list.SelectedIndex;
        if (i < 0 || i >= songs.Count) { SetStatus("Pilih dulu lagu di daftar."); return; }
        _engine.SetQueue(songs, i);
        await PlayQueueIndexAsync(i);
    }

    private async Task PlayQueueIndexAsync(int index)
    {
        var song = _engine.Queue.ElementAtOrDefault(index);
        if (song == null) return;
        SetStatus("Memuat lagu: " + song.Title);
        await _engine.PlayIndexAsync(index, _ytdlp, _settings.Quality);
        AddToHistory(song);
        UpdateTransportLabels();
    }

    /// <summary>Tombol Berikutnya: hormati Mode lanjut putar terpilih,
    /// dan sampaikan dengan jujur bila mode Channel jatuh kembali ke Campur.</summary>
    private async Task PlayNextAsync()
    {
        var pick = _engine.ComputeNextPick();
        if (pick.Index < 0)
        {
            SetStatus(pick.FellBackToCampur
                ? "Tidak ada lagi lagu dari channel yang sama, dan antrean sudah selesai."
                : "Tidak ada lagu berikutnya. Antrean sudah selesai.");
            return;
        }
        if (pick.FellBackToCampur)
            SetStatus("Tidak ada lagi lagu dari channel yang sama di antrean. Lanjut dengan mode Campur.");
        await PlayQueueIndexAsync(pick.Index);
    }

    private void AddToHistory(Song song)
    {
        _history.RemoveAll(s => s.Id == song.Id);
        _history.Insert(0, song);
        if (_history.Count > 50) _history = _history.Take(50).ToList();
        JsonFileStore.Save(AppPaths.HistoryPath, _history);
    }

    private async Task DownloadSelectedAsync()
    {
        var song = SelectedSong();
        if (song == null) { SetStatus("Pilih dulu lagu di daftar."); return; }
        string folder = string.IsNullOrWhiteSpace(_settings.DownloadFolder)
            ? AppPaths.DefaultDownloadFolder
            : _settings.DownloadFolder;
        SetStatus("Mengunduh audio MP3: " + song.Title + " ke folder " + folder);
        _downloadButton.Enabled = false;
        try
        {
            await _ytdlp.DownloadAudioAsync(song, folder);
            SetStatus("Unduhan MP3 selesai: " + song.Title + " tersimpan sebagai MP3 di " + folder);
        }
        catch (Exception ex)
        {
            SetStatus("Unduhan gagal. " + ex.Message);
        }
        finally { _downloadButton.Enabled = true; }
    }

    // ------------------------------------------------------------ transport

    private void UpdateTransportLabels()
    {
        var cur = _engine.Current;
        _nowPlayingLabel.Text = cur == null
            ? "Belum ada lagu yang diputar."
            : "Sedang diputar: " + cur.DisplayText;
        _pauseButton.Text = _engine.IsPlaying ? "Jeda" : "Lanjut";
    }

    private void UpdateSeek()
    {
        long len = _engine.LengthMs;
        long t = _engine.TimeMs;
        if (len > 0 && !_seekBar.Capture)
        {
            int v = (int)(t * 1000 / len);
            if (v >= _seekBar.Minimum && v <= _seekBar.Maximum) _seekBar.Value = v;
        }
        if (_engine.Current != null) UpdateTransportLabels();
    }

    private void SeekFromBar()
    {
        long len = _engine.LengthMs;
        if (len > 0) _engine.Seek(len * _seekBar.Value / 1000);
    }

    private void SetStatus(string msg) => _statusLabel.Text = msg;

    // ------------------------------------------------------------ penampilan

    private void ApplyAppearance()
    {
        float scale = _settings.FontScale;
        Font = new Font("Segoe UI", 10f * scale);
        Color accent = _settings.AccentColorName switch
        {
            "Biru" => Color.SteelBlue,
            "Hijau" => Color.SeaGreen,
            "Ungu" => Color.MediumPurple,
            "Oranye" => Color.DarkOrange,
            _ => Color.Firebrick
        };
        foreach (var b in new[] { _searchButton, _playButton, _pauseButton })
        {
            b.BackColor = accent;
            b.ForeColor = Color.White;
        }
    }

    private void SaveAll()
    {
        JsonFileStore.Save(AppPaths.SettingsPath, _settings);
        JsonFileStore.Save(AppPaths.HistoryPath, _history);
        JsonFileStore.Save(AppPaths.PlaylistPath, _playlist);
    }

    // ------------------------------------------------------------ pintasan

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.Space:
                _engine.TogglePause(); UpdateTransportLabels(); return true;
            case Keys.Control | Keys.Right:
                _ = PlayNextAsync(); return true;
            case Keys.Control | Keys.Left:
                { int i = _engine.PrevIndex(); if (i >= 0) _ = PlayQueueIndexAsync(i); return true; }
            case Keys.Control | Keys.Up:
                _volumeBar.Value = Math.Min(100, _volumeBar.Value + 5); return true;
            case Keys.Control | Keys.Down:
                _volumeBar.Value = Math.Max(0, _volumeBar.Value - 5); return true;
            case Keys.Control | Keys.Enter:
                _ = PlaySelectedAsync(); return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
