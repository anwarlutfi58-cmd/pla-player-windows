namespace PlaPlayer.Core;

public enum PlaylistSortMode
{
    PertamaDitambahkan,
    TerakhirDitambahkan,
    Nama
}

/// <summary>Urutan Playlist seperti di YouTube. Murni, dites unit.</summary>
public static class PlaylistSorter
{
    public static List<Song> Sort(IReadOnlyList<Song> songs, PlaylistSortMode mode) => mode switch
    {
        PlaylistSortMode.PertamaDitambahkan => songs.OrderBy(s => s.AddedAt).ToList(),
        PlaylistSortMode.TerakhirDitambahkan => songs.OrderByDescending(s => s.AddedAt).ToList(),
        _ => songs.OrderBy(s => s.Title, StringComparer.OrdinalIgnoreCase).ToList(),
    };

    public static string DisplayName(PlaylistSortMode m) => m switch
    {
        PlaylistSortMode.PertamaDitambahkan => "Pertama ditambahkan",
        PlaylistSortMode.TerakhirDitambahkan => "Terakhir ditambahkan",
        _ => "Nama"
    };

    public static PlaylistSortMode FromDisplayName(string? name) => name switch
    {
        "Terakhir ditambahkan" => PlaylistSortMode.TerakhirDitambahkan,
        "Nama" => PlaylistSortMode.Nama,
        _ => PlaylistSortMode.PertamaDitambahkan
    };
}
