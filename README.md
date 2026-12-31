# TileKeeper

**Bahasa Indonesia** · [English](README.en.md)

[![Rilis terbaru](https://img.shields.io/github/v/release/asqal90/TileKeeper?label=rilis%20terbaru)](https://github.com/asqal90/TileKeeper/releases/latest)
[![Unduh](https://img.shields.io/badge/unduh-Windows-0078D6?logo=windows&logoColor=white)](https://asqal90.github.io/TileKeeper/#pasang)
[![Unduhan paket aplikasi](https://img.shields.io/endpoint?url=https://raw.githubusercontent.com/ASQAL90/TileKeeper/badges/app-downloads.json&cacheSeconds=3600)](https://github.com/asqal90/TileKeeper/releases)
[![Situs](https://img.shields.io/badge/situs-asqal90.github.io%2FTileKeeper-2ea44f)](https://asqal90.github.io/TileKeeper/)
[![Lisensi](https://img.shields.io/badge/lisensi-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows-0078D6?logo=windows&logoColor=white)](https://github.com/asqal90/TileKeeper/releases)

Aplikasi tray Windows yang mengingat jendela apa saja yang harus tetap berjalan dan di mana letaknya di monitor — dan menjaga semuanya tetap begitu. Cocok buat yang suka monitoring dan malas menata ulang aplikasi berulang-ulang.

## Ceritanya kenapa saya bikin ini

Saya kerja monitoring, salah satunya mengawasi SCADA, dan aplikasi-aplikasi monitoring saya buka lewat VNC dan RDP. Setiap kali koneksi putus dan tersambung ulang, semua aplikasi harus saya buka lagi dan ditata ulang posisinya di layar. Repetitif dan membosankan.

Ide awalnya sebenarnya sederhana. Saya cuma ingin aplikasi yang mengecek berkala lewat task manager — apakah aplikasi yang harus dijaga masih jalan atau tidak. Kalau mati, dijalankan lagi. Selain itu, dia juga mengecek berkala apakah aplikasi, shortcut, VNC, atau RDP itu masih berada di posisi / petak / cell-nya.

Konsep pemetaan layarnya yaitu membagi layar menjadi beberapa cell. Dari situ dicari koordinat tengahnya (atau z-index-nya), koordinat x/y, serta tinggi dan lebarnya. Setelah tahu jendela harus di mana, TileKeeper menggambar ulang form terluar (outer form) dari window aplikasi itu — bisa menghapus border, menghilangkan title bar, dan lain-lain.

Cukup sederhana, tapi bermanfaat banget untuk pekerjaan saya sehari-hari.

Dia juga ingat di monitor dan kolom mana setiap jendela harus ditempatkan. Maksimal 9 cell (3×3) per layar dan maksimal 4 layar. Konfigurasi 3 dan 4 layar sudah diuji memakai virtual display driver untuk mensimulasikan hingga 4 monitor fisik sekaligus.

## Cara kerjanya

- **Keep Running**: daftar aplikasi yang harus tetap hidup; kalau ada yang mati, dijalankan lagi otomatis (interval bisa diatur).
- **Menata otomatis**: setiap jendela yang cocok dipindah ke monitor dan cell yang kamu tentukan.
- **Tiling**: atur sendiri baris x kolom per layar (sampai 3x3) atau biarkan otomatis.
- **Pin**: pasangkan aplikasi ke cell tertentu; sisanya mengisi berurutan.
- **Borderless**: hilangkan title bar supaya rapat edge-to-edge.
- **Argument-aware**: aplikasi yang sama dengan argumen beda dianggap jendela terpisah.
- **Largest window**: kalau satu aplikasi punya banyak jendela, pilih yang terbesar.
- **Enabled per aplikasi**: checkbox di tiap daftar bisa dimatikan sementara tanpa menghapus entri. Di tab **Keep Apps Running** itu menghentikan penjagaan agar tidak dijalankan ulang; di tab **Arrange Windows** itu menghentikan penataan jendela. Efeknya terpisah.
- **Update check**: di tab **Display & Settings**, TileKeeper bisa mengecek rilis terbaru di GitHub lalu membuka halaman unduhannya. Aplikasi tidak mengganti file sendiri otomatis.
- **Proteksi proses**: secara default Task Manager tidak bisa mengakhiri TileKeeper dari akun user biasa. Bisa dimatikan lewat checkbox **Block Task Manager End Task for standard users** di tab **Display & Settings**, lalu restart. Keluar tetap lewat menu tray **Exit**.

Cocok buat monitoring SCADA dan aplikasi VNC/RDP, tapi bisa dipakai buat apa pun yang jendelanya perlu dijaga tetap di tempatnya — termasuk layar Andon: papan performa, counting produksi, dashboard, dan aplikasi sejenis tampil berdampingan di satu layar, dan selalu kembali ke tempatnya meski layar dimatikan lalu dihidupkan lagi. Kalau mau jalan otomatis dari awal Windows nyala, simpan shortcut TileKeeper ke folder Startup (Win+R → `shell:startup` → tempel shortcut-nya).

## Cara pakai

1. Unduh `TileKeeper-win.zip` dari [halaman rilis](https://github.com/ASQAL90/TileKeeper/releases/latest) (butuh .NET Framework 4.8). TileKeeper tidak punya installer; ekstrak ZIP ke folder sendiri.
2. Jalankan `TileKeeper.exe`; ikon muncul di tray.
3. Klik kanan ikon → **Show**, buka tab **Keep Apps Running**, klik **Add...**, dan pilih `.lnk`, `.appref-ms`, `.rdp`, `.vnc`, atau `.exe`.
4. Nyalakan **Keep Running** dan atur interval (15–30 detik sudah cukup).
5. Buka tab **Arrange Windows**, centang aplikasi di layar yang diinginkan, atur **Rows**/**Cols**.
6. Klik cell di preview untuk pin aplikasi ke cell tertentu.
7. Klik **Save & Close**. Selesai.

Dua sesi VNC ke server yang sama? Buat dua shortcut dengan argumen berbeda, tambahkan dua-duanya, centang dua-duanya di layar 2, set **Cols = 2**, nyalakan **AutoFit**. Setiap reconnect, dua-duanya balik otomatis ke posisinya.

## Screenshots

|  |  |
|---|---|
| ![Keep Apps Running tab](https://asqal90.github.io/TileKeeper/screenshot-programs.png) | ![Arrange Windows tab](https://asqal90.github.io/TileKeeper/screenshot-position.png) |
| Keep Apps Running — daftar aplikasi, checkbox **Enabled**, kolom Program dan Path | Arrange Windows — layar 1–4, cell 3×3, AutoFit, Borderless |
| ![Display & Settings tab](https://asqal90.github.io/TileKeeper/screenshot-system.png) | ![Tray menu](https://asqal90.github.io/TileKeeper/screenshot-tray-menu.png) |
| Display & Settings — display resolution hold dan update check | Tray menu — Show, About, Exit |

## Menambah program

Ada dua cara: seret file dari Explorer langsung ke daftar (tab **Keep Apps Running** atau **Arrange Windows**), atau klik **Add…** lalu pilih filenya — bisa beberapa sekaligus. **Remove** menghapus baris dan sekaligus membersihkan program itu dari daftar screen. Untuk mengganti file pada sebuah baris, hapus lalu tambahkan yang baru. Menambahkan di **Keep Apps Running** juga menambah baris yang sama di **Arrange Windows**; setelah itu Enable dan Remove di kedua daftar berjalan sendiri-sendiri.

![Tombol Add dan area drop](https://asqal90.github.io/TileKeeper/screenshot-programs-annotated.png)

| Berkas | Keterangan |
|---|---|
| `.lnk` | Shortcut apa pun: desktop, Start menu, atau shortcut ClickOnce |
| `.exe` | Programnya langsung |
| `.rdp` | Koneksi Remote Desktop tersimpan, file yang biasa diklik dua kali |
| `.vnc` | Koneksi VNC tersimpan; dibuka lewat viewer yang terpasang (TightVNC, UltraVNC, RealVNC, dan sejenisnya) |
| `.appref-ms` | Aplikasi ClickOnce dari Start menu |

File yang sama tidak ditambahkan dua kali. Dua shortcut ke program yang sama dengan argumen berbeda tetap jadi dua baris, jadi dua host VNC atau dua tampilan SCADA punya posisi sendiri-sendiri. TileKeeper tidak bisa menambahkan dirinya sendiri.

File teks, dokumen, gambar, atau video belum bisa dijalankan ulang — walaupun bisa dipilih lewat **All Files**. Rencana dukungan asosiasi file dan batasannya ada di [`docs/SUPPORTED-FILES.md`](docs/SUPPORTED-FILES.md).

## Contoh tata letak

Simulasi perilaku TileKeeper di beberapa monitor untuk kebutuhan industri: SCADA Line 1, PIB Monitoring, Production Performance, Quality Tracking, Production Lot Tracking, Alarm Management, Utility & Energy, CCTV, serta Server & Network. Saat **Borderless** tidak dicentang, jendela WinForms/WPF tetap memakai title bar dan border tipis; saat Borderless aktif, title bar dan bordernya dihapus sehingga jendela menempel edge-to-edge. Saat **AutoFit** aktif, setiap jendela mengisi petaknya; saat AutoFit mati, setiap program memenuhi area kerja monitor.

Semua gambar di bagian ini adalah **mock desain, bukan tangkapan layar asli dan bukan hasil produksi nyata**. Angka, nama line, alarm, monitor, aplikasi, dan tata letaknya dibuat-buat untuk ilustrasi. Kalau ada kemiripan dengan pabrik, line, atau sistem tertentu, itu kebetulan. Tangkapan layar penggunaan asli tidak bisa dipublikasikan karena menyangkut sensitivitas dan kerahasiaan data perusahaan.

|  |  |
|---|---|
| ![SCADA borderless dan PIB Monitoring dengan title bar serta border](https://asqal90.github.io/TileKeeper/mock-2-apps.png) | ![Kombinasi Borderless on/off dan AutoFit on/off di empat monitor](https://asqal90.github.io/TileKeeper/mock-4-apps.png) |
| AutoFit aktif: SCADA borderless, PIB border mode (title bar + border tipis) | Empat monitor: SCADA borderless, PIB border mode, Performance + Quality bertitle bar, Lot Tracking full-area saat AutoFit mati |
| ![Tiga monitor dengan borderless, border mode, dan AutoFit mati](https://asqal90.github.io/TileKeeper/mock-6-apps.png) | ![Empat monitor dengan borderless dan border mode bergantian](https://asqal90.github.io/TileKeeper/mock-9-apps.png) |
| Tiga monitor: control borderless, production border mode, traceability full-area tanpa title bar (AutoFit mati) | Empat monitor, sembilan aplikasi: borderless dan border mode bergantian, AutoFit aktif |

## Unduh

### v1.2.5 (terbaru)

Pembersihan rilis ini:

- **Repositori dan arsip source lebih bersih**: materi presentasi internal dan panduan HTML duplikat dihapus; source zip rilis tidak lagi membawa dokumen internal.
- **Kredit di jendela About dirapikan**: identitas pembuat, kontak, dan lisensi tetap ada.
- Perilaku penataan jendela dan format config tetap sama dengan v1.2.4.

### v1.2.3

Perbaikan rilis ini:

- **Checklist Screen 1–4** dibangun ulang dari centang yang terlihat di UI. Uncheck yang belum disimpan tidak lagi muncul kembali saat aplikasi ditambah, dan aplikasi yang sama tidak bisa tercentang di dua layar. Baris grayed tetap bisa di-uncheck.
- **Layar diskonek tetap bisa dibersihkan**: checklist dan grid map-nya aktif untuk uncheck, Clear cell, dan Auto-fill, tetapi program baru tidak bisa di-assign ke layar itu. Memindahkan program ke layar yang terhubung otomatis melepas centang lama di layar diskonek.
- **Config lebih tahan rusak**: XML tidak valid, file kosong, key ganda, config hilang, atau config yang kehilangan sebagian key dipulihkan otomatis dari backup sehat atau digabung dengan default. Hasil repair ditulis ke file config yang benar-benar dibaca aplikasi; file rusak diarsipkan di `%AppData%\TileKeeper\broken\`. `user.config` tidak lagi dipakai untuk menyimpan versi, jadi error section `userSettings` tidak berulang.
- **Timer divalidasi 1–3600 detik dan langsung ditulis balik**. Nilai kosong/non-angka memakai default, nilai ekstrem di-clamp; tidak ada lagi crash atau timer negatif/nol.
- **Daftar CSV, slot, pin, dan reserved cell** lebih aman terhadap config yang tidak sejajar atau berisi nilai di luar grid 3×3.
- **Backup tidak tertimpa config rusak**, dan gagal Save menampilkan error tanpa menutup jendela (termasuk pesan khusus untuk config read-only).

Rilis `v1.2.2` tetap tersedia sebagai riwayat.

### v1.2.2

Perbaikan dan penyesuaian rilis ini:

- **X di title bar** kembali menyembunyikan jendela ke systray (tanpa mengubah `ShowInTaskbar` saat jendela dibuka).
- Form sekarang **fixed size** — tidak bisa di-resize atau dimaksimalkan.
- Daftar **Screen 1–4** diperpanjang sampai bawahnya sejajar dengan **grid map**; grid map juga tidak lagi menimpa checkbox **Borderless**.
- Di tab **Display & Settings**, tombol **About** dipindah ke kanan bawah dan **Process Protection** mengambil posisinya yang lama.
- Tombol **Reset Programs & Layout** sekarang menampilkan peringatan konfirmasi (default **No**), lalu menghapus dan mengembalikan seluruh `app.config` ke nilai awal secara permanen — termasuk cadangan di `%AppData%\TileKeeper\`.
- Checkbox **Enable** pada baris Arrange dan checkbox **ScreenN** langsung berlaku di siklus berikutnya tanpa Save.
- **Identitas baris sekarang stabil**: setiap program mendapat ID persisten di `app.config`, dan `Screen1`–`Screen4` serta pin grid menyimpan ID tersebut, bukan nama/argumen yang berubah saat ada duplikat. Remove menghapus tepat satu ID; entri saudara yang nama/argumennya sama tidak ikut terhapus atau muncul sebagai duplikat. Config lama otomatis dimigrasikan sekali saat aplikasi dibuka, dengan cadangan dibuat lebih dulu.
- Mengurangi kedip saat membuka jendela dari tray: `Screen.AllScreens` di-cache, save config dilakukan sekali, dan rebuild daftar dibungkus penekanan repaint.

Rilis `v1.2.1` tetap tersedia sebagai riwayat.

### v1.2.1

Perbaikan rilis ini:

- Mengatasi `NullReferenceException` saat checkbox **Enable** di **Arrange Windows** dicentang/centang ulang. Baris yang sedang ditambahkan/dihapus tidak lagi dibaca saat snapshot live diperbarui.
- Menghilangkan jalur yang bisa membuat aplikasi membuka proses pengganti berulang kali; sekarang hanya satu instance yang diizinkan dan perbaikan `app.config` dilakukan di proses yang sama.

Rilis `v1.2.0` dan `v1.2.1` tetap tersedia sebagai riwayat, tetapi paket `v1.2.5` adalah yang disarankan.

### v1.2.0

| Berkas | Keterangan |
|---|---|
| [TileKeeper-win.zip](https://github.com/ASQAL90/TileKeeper/releases/latest/download/TileKeeper-win.zip) | `TileKeeper.exe` + `TileKeeper.exe.config`, tanpa installer |
| [SHA256SUMS.txt](https://github.com/ASQAL90/TileKeeper/releases/latest/download/SHA256SUMS.txt) | Checksum SHA-256 |

Perubahan utama v1.2.0:

- Checkbox **Enable** langsung berlaku di siklus berikutnya, tanpa perlu Save. Aplikasi yang sedang berjalan tidak ikut ditutup.
- Menambah program di **Keep Apps Running** otomatis menambah baris yang sama di **Arrange Windows**. Setelah itu Enable/Remove kedua daftar independen.
- **Remove** ikut menghapus program dari keempat daftar screen, jadi tidak ada entri yatim yang tersisa.
- Tombol **Edit** dihapus; ganti target dengan Remove lalu Add.
- Daftar **Arrange Windows** menampilkan sekitar enam baris tanpa memperbesar jendela.
- Klik dua kali ikon tray membuka jendela, dan jendela muncul tanpa reload atau redraw.

### v1.1.0

- Checkbox **Enable** terpisah untuk **Keep Apps Running** dan **Arrange Windows**.
- Tombol **Check for updates** dan **Open release page** di tab **Display & Settings**.
- UI bahasa Inggris: **Keep Apps Running**, **Arrange Windows**, **Display & Settings**, **Save & Close**, **Reset Programs & Layout**.
- Opsi **Process Protection** (`EnableTerminateProtection`, default aktif) yang bisa dimatikan lalu restart.

### v1.0.0

Rilis sebelumnya: [v1.0.0](https://github.com/ASQAL90/TileKeeper/releases/tag/v1.0.0).

Butuh .NET Framework 4.8. Build belum ditandatangani, jadi SmartScreen mungkin memberi peringatan pertama kali jalan: pilih **Info selengkapnya**, lalu **Jalankan saja** (di Windows berbahasa Inggris: **More info**, lalu **Run anyway**). Tidak ada installer; ekstrak ZIP ke folder sendiri lalu jalankan `TileKeeper.exe`. Langkah lengkapnya ada di [bagian cara memasang situs](https://asqal90.github.io/TileKeeper/#pasang). Kalau ada kendala, lihat [panduan kendala TileKeeper](https://asqal90.github.io/TileKeeper/panduan.html).

## Lisensi

MIT, lihat [LICENSE](LICENSE). `nunit.framework.dll` di proyek tes membawa lisensi sendiri.
