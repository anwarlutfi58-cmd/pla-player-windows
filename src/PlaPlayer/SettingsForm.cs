using PlaPlayer.Core;

namespace PlaPlayer;

/// <summary>Jendela Pengaturan: kualitas streaming, folder unduhan,
/// ukuran teks, warna aksen, dan pembaruan mesin pencari (yt-dlp).</summary>
public sealed class SettingsForm : Form
{
    private readonly AppSettings _settings;
    private readonly YtDlpService _ytdlp;

    private readonly ComboBox _qualityCombo = new();
    private readonly TextBox _folderBox = new();
    private readonly ComboBox _textSizeCombo = new();
    private readonly ComboBox _accentCombo = new();
    private readonly ListBox _modeList = new();
    private readonly Label _statusLabel = new();

    public SettingsForm(AppSettings settings, YtDlpService ytdlp)
    {
        _settings = settings;
        _ytdlp = ytdlp;

        Text = "Pengaturan PLA Player";
        Width = 560;
        Height = 500;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 10f * settings.FontScale);

        var qualityLabel = new Label { Text = "Kualitas Streaming:", AccessibleName = "Label kualitas streaming" };
        qualityLabel.SetBounds(12, 14, 200, 23);
        Controls.Add(qualityLabel);

        _qualityCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _qualityCombo.AccessibleName = "Pilihan kualitas streaming";
        _qualityCombo.SetBounds(12, 40, 300, 27);
        _qualityCombo.Items.AddRange(new object[] { "Rendah", "Menengah", "Tinggi" });
        _qualityCombo.SelectedItem = settings.QualityName;
        Controls.Add(_qualityCombo);

        var folderLabel = new Label { Text = "Folder Unduhan Audio:", AccessibleName = "Label folder unduhan" };
        folderLabel.SetBounds(12, 84, 220, 23);
        Controls.Add(folderLabel);

        _folderBox.AccessibleName = "Kotak folder unduhan audio";
        _folderBox.SetBounds(12, 110, 380, 27);
        _folderBox.Text = string.IsNullOrWhiteSpace(settings.DownloadFolder)
            ? AppPaths.DefaultDownloadFolder
            : settings.DownloadFolder;
        Controls.Add(_folderBox);

        var browseButton = new Button { Text = "Pilih Folder", AccessibleName = "Tombol pilih folder unduhan" };
        browseButton.SetBounds(404, 108, 128, 30);
        browseButton.Click += (_, _) =>
        {
            using var dlg = new FolderBrowserDialog
            {
                Description = "Pilih folder tempat audio unduhan disimpan",
                SelectedPath = _folderBox.Text
            };
            if (dlg.ShowDialog(this) == DialogResult.OK) _folderBox.Text = dlg.SelectedPath;
        };
        Controls.Add(browseButton);

        var textLabel = new Label { Text = "Ukuran Teks:", AccessibleName = "Label ukuran teks" };
        textLabel.SetBounds(12, 154, 200, 23);
        Controls.Add(textLabel);

        _textSizeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _textSizeCombo.AccessibleName = "Pilihan ukuran teks";
        _textSizeCombo.SetBounds(12, 180, 300, 27);
        _textSizeCombo.Items.AddRange(new object[] { "Kecil", "Sedang", "Besar", "Sangat Besar" });
        _textSizeCombo.SelectedItem = settings.TextSizeName;
        Controls.Add(_textSizeCombo);

        var accentLabel = new Label { Text = "Warna Aksen:", AccessibleName = "Label warna aksen" };
        accentLabel.SetBounds(12, 224, 200, 23);
        Controls.Add(accentLabel);

        _accentCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _accentCombo.AccessibleName = "Pilihan warna aksen";
        _accentCombo.SetBounds(12, 250, 300, 27);
        _accentCombo.Items.AddRange(new object[] { "Merah", "Biru", "Hijau", "Ungu", "Oranye" });
        _accentCombo.SelectedItem = settings.AccentColorName;
        Controls.Add(_accentCombo);

        var modeLabel = new Label { Text = "Mode Lanjut Putar:", AccessibleName = "Label mode lanjut putar" };
        modeLabel.SetBounds(12, 294, 200, 23);
        Controls.Add(modeLabel);

        // Daftar vertikal, satu mode per baris, supaya ramah NVDA.
        _modeList.AccessibleName = "Pilihan mode lanjut putar";
        _modeList.SetBounds(12, 320, 300, 58);
        _modeList.Items.AddRange(NextTrackPicker.DisplayNames);
        _modeList.SelectedItem = settings.PlayModeName;
        Controls.Add(_modeList);

        var updateButton = new Button
        {
            Text = "Perbarui Mesin Pencari (yt-dlp)",
            AccessibleName = "Tombol perbarui mesin pencari yt-dlp"
        };
        updateButton.SetBounds(12, 392, 280, 32);
        updateButton.Click += async (_, _) =>
        {
            updateButton.Enabled = false;
            _statusLabel.Text = "Memperbarui yt-dlp...";
            try
            {
                string output = await _ytdlp.SelfUpdateAsync();
                _statusLabel.Text = "Pembaruan yt-dlp selesai. " +
                    output.Split('\n').LastOrDefault(l => l.Trim().Length > 0)?.Trim();
            }
            catch (Exception ex)
            {
                _statusLabel.Text = "Pembaruan yt-dlp gagal. " + ex.Message;
            }
            finally { updateButton.Enabled = true; }
        };
        Controls.Add(updateButton);

        _statusLabel.AccessibleName = "Status pengaturan";
        _statusLabel.SetBounds(12, 432, 520, 23);
        Controls.Add(_statusLabel);

        var saveButton = new Button { Text = "Simpan", AccessibleName = "Tombol simpan pengaturan", DialogResult = DialogResult.OK };
        saveButton.SetBounds(304, 392, 110, 32);
        saveButton.Click += (_, _) =>
        {
            if (_qualityCombo.SelectedItem is string q) settings.QualityName = q;
            settings.DownloadFolder = _folderBox.Text.Trim();
            if (_textSizeCombo.SelectedItem is string t) settings.TextSizeName = t;
            if (_accentCombo.SelectedItem is string a) settings.AccentColorName = a;
            if (_modeList.SelectedItem is string md) settings.PlayModeName = md;
        };
        Controls.Add(saveButton);

        var cancelButton = new Button { Text = "Batal", AccessibleName = "Tombol batal", DialogResult = DialogResult.Cancel };
        cancelButton.SetBounds(422, 392, 110, 32);
        Controls.Add(cancelButton);

        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }
}
