using System.Text.Json;

namespace PlaPlayer.Core;

/// <summary>Pengaturan aplikasi, disimpan sebagai JSON di folder data aplikasi.</summary>
public sealed class AppSettings
{
    public string QualityName { get; set; } = "Menengah";
    public string DownloadFolder { get; set; } = "";
    public string TextSizeName { get; set; } = "Sedang";
    public string AccentColorName { get; set; } = "Merah";
    public string PlaylistSortName { get; set; } = "Pertama ditambahkan";
    public string PlayModeName { get; set; } = "Campur";

    public StreamingQuality Quality => QualityPolicy.FromDisplayName(QualityName);
    public PlaylistSortMode PlaylistSort => PlaylistSorter.FromDisplayName(PlaylistSortName);
    public PlayMode PlayMode => NextTrackPicker.FromDisplayName(PlayModeName);

    /// <summary>Pengali ukuran huruf UI menurut pilihan Ukuran Teks.</summary>
    public float FontScale => TextSizeName switch
    {
        "Kecil" => 0.9f,
        "Besar" => 1.25f,
        "Sangat Besar" => 1.5f,
        _ => 1.0f
    };
}

/// <summary>Penyimpanan JSON sederhana satu berkas per data.</summary>
public static class JsonFileStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static T Load<T>(string path) where T : new()
    {
        try
        {
            if (File.Exists(path))
                return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options) ?? new T();
        }
        catch { /* berkas rusak -> mulai dari bawaan */ }
        return new T();
    }

    public static void Save<T>(string path, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(value, Options));
    }
}

/// <summary>Folder data aplikasi: %AppData%\PlaPlayer.</summary>
public static class AppPaths
{
    public static string DataDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PlaPlayer");

    public static string SettingsPath => Path.Combine(DataDir, "settings.json");
    public static string PlaylistPath => Path.Combine(DataDir, "playlist.json");
    public static string HistoryPath => Path.Combine(DataDir, "history.json");

    public static string DefaultDownloadFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "PlaPlayer");
}
