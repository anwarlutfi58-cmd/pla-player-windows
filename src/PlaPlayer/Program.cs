using System.Diagnostics;
using LibVLCSharp.Shared;
using PlaPlayer.Core;

namespace PlaPlayer;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Contains("--self-test"))
        {
            Environment.Exit(SelfTest.Run());
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

/// <summary>Uji mandiri tanpa tampilan: memeriksa yt-dlp terbundel,
/// ffmpeg terbundel (untuk unduhan MP3), dan inisialisasi VLC. Hasil
/// ditulis ke pla-selftest.txt di samping aplikasi dan kode keluar 0
/// bila semua beres. Dipakai CI sebagai gerbang artifact.</summary>
internal static class SelfTest
{
    public static int Run()
    {
        var lines = new List<string>();
        bool ok = true;

        var ytdlp = YtDlpService.Bundled();
        if (!ytdlp.Exists)
        {
            lines.Add("YTDLP_MISSING");
            ok = false;
        }
        else
        {
            try
            {
                string version = ytdlp.VersionAsync().GetAwaiter().GetResult();
                lines.Add("YTDLP_OK " + version);
            }
            catch (Exception ex)
            {
                lines.Add("YTDLP_FAIL " + ex.Message);
                ok = false;
            }
        }

        string ffmpegPath = Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe");
        if (!File.Exists(ffmpegPath))
        {
            lines.Add("FFMPEG_MISSING");
            ok = false;
        }
        else
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = ffmpegPath,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                psi.ArgumentList.Add("-version");
                using var proc = Process.Start(psi)!;
                string stdout = proc.StandardOutput.ReadToEnd();
                proc.WaitForExit();
                string firstLine = stdout.Split('\n').FirstOrDefault()?.Trim() ?? "";
                lines.Add("FFMPEG_OK " + firstLine);
            }
            catch (Exception ex)
            {
                lines.Add("FFMPEG_FAIL " + ex.Message);
                ok = false;
            }
        }

        try
        {
            LibVLCSharp.Shared.Core.Initialize();
            using var vlc = new LibVLC();
            using var player = new MediaPlayer(vlc);
            lines.Add("VLC_OK " + vlc.Version);
        }
        catch (Exception ex)
        {
            lines.Add("VLC_FAIL " + ex.Message);
            ok = false;
        }

        lines.Add(ok ? "SELFTEST_OK" : "SELFTEST_FAIL");
        string text = string.Join(Environment.NewLine, lines);
        try { Console.WriteLine(text); } catch { /* WinExe tanpa konsol */ }
        try
        {
            File.WriteAllText(
                Path.Combine(AppContext.BaseDirectory, "pla-selftest.txt"), text);
        }
        catch { /* abaikan */ }
        return ok ? 0 : 1;
    }
}
