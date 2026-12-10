# BUILD REPORT — PLA Player untuk Windows v1

Tanggal: Kamis, 2026-12-10 (WIB)
Repo: https://github.com/anwarlutfi58-cmd/pla-player-windows
Aplikasi: **PLA Player** untuk Windows — C# .NET 8 WinForms (ramah NVDA)

## Hasil akhir (commit 4092205)

| Cek | Hasil |
|---|---|
| GitHub Actions run **48510327682** | ✅ SUCCESS — https://github.com/anwarlutfi58-cmd/pla-player-windows/actions/runs/48510327682 |
| Artifact **PLA-Player-Windows** | ✅ Satu-satunya artifact, 186.895.167 byte (±178 MB), tidak kosong, belum kedaluwarsa |
| Tes unit di CI | ✅ Lulus (12 tes: parser pencarian, parser format, kebijakan kualitas, perankingan channel, urutan playlist, pengaturan) |
| Self-test paket jadi di runner | ✅ `YTDLP_OK 2026.12.06`, `VLC_OK`, `SELFTEST_OK` — dijalankan pada EXE hasil akhir yang sudah ditandatangani |
| Penandatanganan | ✅ signtool di CI, signer CN=Anwar (sertifikat PLA yang sama, lihat bawah) |

Isi paket (ZIP di dalam artifact): folder portable berisi `PLA-Player.exe`
(beserta runtime .NET self-contained dan folder `libvlc`), `yt-dlp.exe`
(versi 2026.12.06, diunduh dari rilis resmi saat build; versinya juga
dicatat di `yt-dlp-version.txt`), `BACA-DULU.txt`, dan `PLA-Player.cer`
(sertifikat publik PLA).

Catatan teknis: publish BUKAN single-file — self-test membuktikan
LibVLCSharp tidak bisa memuat libvlc dari single-file (run 2 gagal
`VLC_FAIL`), jadi paket berupa folder portable yang di-zip. Tetap tanpa
proses instal: ekstrak ZIP, jalankan EXE.

## Fitur v1 (setara inti Android)

- Cari lagu YouTube (yt-dlp `ytsearch20`), daftar hasil satu item = satu
  pengumuman utuh "Judul, oleh Channel, durasi X" untuk NVDA.
- Putar audio via VLC: Putar, Jeda/Lanjut, Sebelumnya, Berikutnya, geser
  posisi (TrackBar), Volume. Jendela diminimalkan -> lagu tetap berbunyi.
- Antrean dari daftar aktif + lanjut otomatis. **Mode lanjut Windows v1
  baru Campur (urutan daftar)** — mode Berdasarkan Channel dan Acak versi
  Android belum ikut; perankingan cerdas channel pada hasil pencarian
  sudah ada (kata cari cocok nama channel -> channel itu di atas).
- Riwayat Putar (maks 50, JSON lokal), Playlist: Simpan ke Playlist,
  Putar Semua, urutan Pertama ditambahkan / Terakhir ditambahkan / Nama.
- Unduh Audio ke folder pilihan (format asli YouTube m4a/webm — tanpa
  konversi mp3 karena ffmpeg tidak dibundel).
- Pengaturan: Kualitas Streaming **Rendah / Menengah / Tinggi** (kebijakan
  pemilih format dites unit: Rendah bitrate terendah ±48 kbps, Menengah
  terdekat 112 kbps rentang 96–128, Tinggi terbaik), Folder Unduhan,
  Ukuran Teks (pengali font UI), Warna Aksen, dan tombol
  **Perbarui Mesin Pencari** yang menjalankan `yt-dlp -U`.
- Pintasan: Ctrl+Enter putar terpilih, Ctrl+Spasi jeda/lanjut,
  Ctrl+Kanan/Kiri berikutnya/sebelumnya, Ctrl+Atas/Bawah volume.
- Tanpa TTS — NVDA yang membacakan. Data tersimpan di `%AppData%\PlaPlayer`.

## Bukti live yt-dlp (mesin ini, yt-dlp 2026.12.06)

- Pencarian "Separuh Aku" -> hasil pertama **"NOAH - Separuh Aku (Official
  Music Video)" — Musica Studios — 261 detik**.
- Info video yang sama: format audio 48,8 / 49,9 / 66,1 / 128,6 / 129,5 kbps
  terurai benar oleh parser aplikasi.
- Range request ke URL audio format 250 -> **HTTP 206, audio/webm,
  1.024 byte terbaca**.

## Tanda tangan Windows — temuan & keputusan

- Ditelusuri seluruh workspace & repo lokal: **tidak ada sertifikat
  code-signing Windows terpisah**. Satu-satunya sertifikat berkunci privat
  adalah kunci bersama PLA (CN=Anwar, O=Anwar editor, C=ID — kunci yang
  sama dengan APK Android).
- Diperiksa secara teknis (bukan diasumsikan): sertifikat itu **tidak
  memiliki ekstensi EKU maupun KeyUsage**, jadi tidak ada batasan
  pemakaian — sah dipakai signtool untuk code signing.
- Bungkus PKCS12 aslinya lawas (RC2-40) yang bisa ditolak alat modern,
  jadi pasangan kunci+sertifikat yang sama dibungkus ulang ke PKCS12
  modern (AES-256). Sidik jari sertifikat tidak berubah:
  **SHA-256 `3C:F4:FF:F1:73:AF:5E:17:D9:F3:18:F3:B8:71:E0:56:22:7B:A1:CA:BA:54:3F:EF:25:E7:A3:51:E1:13:C2:8F`** — sama persis dengan sertifikat APK Android PLA.
- Kunci hanya tersimpan di vault lokal `~/workspace/pla-player-windows-signing/`
  dan sebagai GitHub Actions secret (`WIN_CERT_BASE64`, `WIN_CERT_PASSWORD`)
  — tidak pernah masuk repo. Workflow menandatangani dengan signtool
  (server timestamp DigiCert, dengan cadangan tanpa timestamp) dan
  memverifikasi EXE tidak berstatus NotSigned.
- Karena sertifikatnya buatan sendiri (self-signed), Windows menampilkan
  status rantai "tidak tepercaya" dan peringatan SmartScreen di komputer
  yang belum mengenalnya. Paket menyertakan `PLA-Player.cer` (publik):
  Lutfi memasangnya SEKALI di laptopnya (Trusted Root + Trusted Publisher,
  perintah certutil ada di BACA-DULU.txt) dan setelah itu aplikasi Windows
  PLA bertanda tangan sama berjalan tanpa peringatan **di laptop itu**.
  Untuk menghilangkan peringatan di semua komputer orang lain perlu
  sertifikat code-signing berbayar atau distribusi Microsoft Store —
  disebutkan sebagai jalan lain, tidak dikerjakan sekarang.

## Batas jujur

- **Portable, bukan installer** — tidak ada proses instal yang bisa gagal:
  unzip -> jalankan `PLA-Player.exe`. SmartScreen adalah peringatan,
  bukan penolakan: "Info selengkapnya -> Tetap jalankan".
- Butuh internet; bila YouTube mengubah sistemnya, yt-dlp bisa perlu
  diperbarui (tombolnya ada di Pengaturan).
- Bukti putar di komputer memakai self-test VLC + live proof yt-dlp;
  putar lagu penuh ujung-ke-ujung dan pembacaan NVDA hanya terbukti di
  laptop Lutfi.
