namespace PlaPlayer.Core;

/// <summary>Pencarian cerdas channel: bila kata cari cocok dengan nama channel,
/// lagu dari channel itu naik ke atas (urutan di dalam kelompok tetap stabil).</summary>
public static class SearchRanker
{
    public static string Normalize(string s) =>
        new string(s.Trim().ToLowerInvariant()
            .Where(c => char.IsLetterOrDigit(c) || c == ' ').ToArray())
            .Replace("  ", " ").Trim();

    /// <summary>Skor kecocokan channel terhadap kata cari. 0 = tidak cocok.</summary>
    public static int ChannelScore(string channel, string query)
    {
        string c = Normalize(channel);
        string q = Normalize(query);
        if (c.Length == 0 || q.Length == 0) return 0;
        if (c == q) return 3;
        if (c.Contains(q) || q.Contains(c)) return 2;
        // Cocok semua kata kata-cari muncul di nama channel.
        string[] words = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 1 && words.All(w => c.Contains(w))) return 1;
        return 0;
    }

    public static List<Song> Rank(IReadOnlyList<Song> songs, string query)
    {
        return songs
            .Select((s, i) => (Song: s, Index: i, Score: ChannelScore(s.Channel, query)))
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Index)
            .Select(x => x.Song)
            .ToList();
    }
}
