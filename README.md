# PLA Player untuk Windows

Versi Windows dari PLA Player: cari lagu di YouTube dan putar audionya saja,
dibangun dengan C# .NET 8 WinForms supaya ramah pembaca layar NVDA
(kontrol Windows standar, semua berlabel jelas, navigasi Tab teratur).

Mesin YouTube memakai yt-dlp (diunduh resmi saat build dan dibundel dalam
paket) dan pemutaran memakai VLC lewat LibVLCSharp. Unduhan audio menjadi
MP3 memakai ffmpeg (build statis gyan.dev) yang juga terbundel. Mode lanjut
putar lengkap seperti Android: Campur, Berdasarkan Channel, dan Acak.

Unduh paket portable dari GitHub Actions (artifact **PLA-Player-Windows**),
ekstrak ZIP, jalankan `PLA-Player.exe`. Baca `BACA-DULU.txt` di dalam paket
untuk cara melewati peringatan SmartScreen dan memasang sertifikat PLA
sekali saja supaya peringatan hilang di laptop Anda.

EXE ditandatangani dengan sertifikat PLA yang sama dengan aplikasi Android
PLA (CN=Anwar) lewat GitHub Actions secret — berkas kuncinya tidak ada di
repo ini.
