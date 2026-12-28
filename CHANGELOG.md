# Riwayat perubahan

## v1.2.5
- Materi presentasi internal dan panduan HTML duplikat dihapus dari repositori serta arsip source.
- Teks kredit di jendela About dirapikan; identitas pembuat, kontak, dan lisensi tetap ada.
- Versi aplikasi dinaikkan ke 1.2.5.0; perilaku penataan jendela dan format config tetap sama dengan 1.2.4.

## v1.2.4
- Ukuran jendela sekarang ikut diperiksa saat menentukan apakah jendela sudah berada di sel yang benar. Pemeriksaan lama hanya membandingkan titik tengah, jadi jendela full-screen di kolom tengah dianggap sudah pas di sel tengah dan tidak pernah dikecilkan ke petaknya setelah AutoFit diubah atau setelah restart. Saat AutoFit dimatikan, jendela juga sekarang selalu memenuhi area kerja monitor.
- Pengaturan `Match largest` sekarang diambil dari baris yang cocok dengan argumen proses. Dua entri exe yang sama dengan argumen berbeda memakai pengaturan `Match largest` masing-masing.
- Di border mode, jendela yang sedang maximized dikembalikan dulu ke keadaan normal sebelum ditempatkan ke sel, sehingga tidak ada lagi jendela yang tetap membawa status maximized setelah dipindah.
- Screenshot di situs dan README sudah memakai tampilan versi 1.2.4.

## v1.2.3
- Checklist Screen 1–4 dibangun ulang dari centang yang terlihat di UI, bukan dari assignment tersimpan. Uncheck yang belum disimpan tidak lagi muncul kembali saat aplikasi ditambah, dan aplikasi yang sama tidak bisa tampil tercentang di dua layar.
- Baris screen yang grayed karena sudah dipakai layar lain tetap bisa di-uncheck, sehingga assignment lama yang duplikat bisa dibersihkan.
- Layar yang tidak terdeteksi tetap bisa dibersihkan: checklist dan grid map-nya aktif untuk uncheck, Clear cell, dan Auto-fill, tetapi pengecekan program baru serta assign program ke sel ditolak. GroupBox menampilkan `(not connected)`. Saat program yang sama dicentang di layar yang terhubung, centang lama di layar yang tidak terdeteksi otomatis dilepas.
- `CycleSeconds`, `CycleKeepScreen`, dan `ResolutionCheckSeconds` divalidasi 1–3600 detik. Nilai kosong atau non-angka memakai default; nilai terlalu besar atau kecil di-clamp. Nilai hasil normalisasi langsung ditulis kembali ke `TileKeeper.exe.config`, jadi tidak hanya berubah di UI. Tidak ada lagi crash `FormatException` atau timer negatif/nol.
- `app.config` yang rusak, hilang, atau kehilangan sebagian key dipulihkan otomatis saat start: backup sehat dipakai lebih dulu, kalau tidak ada, nilai yang masih terbaca digabung dengan default. Hasil repair benar-benar ditulis ke file config yang dibaca aplikasi, bukan ke path lain. File rusak diarsipkan di `%AppData%\TileKeeper\broken\`.
- Semua bagian (startup repair, backup, restore, form, dan migrasi versi) memakai satu path config yang sama dari `AppDomain.SetupInformation.ConfigurationFile`, sehingga repair tidak lagi menulis ke file yang berbeda dari yang dibaca .NET.
- `LastVersion` dipindahkan dari `user.config` ke `appSettings`. File `user.config` yang rusak tidak lagi memicu dialog "Unrecognized configuration section userSettings" berulang; file `user.config` yang XML-nya rusak dibersihkan saat start.
- Backup `%AppData%\TileKeeper\TileKeeper.exe.config` tidak lagi ditimpa kalau config yang sedang aktif tidak lengkap atau tidak bisa dibaca. Restore hanya memakai backup yang valid; backup dari versi lama tetap bisa dipakai dan key baru dilengkapi otomatis.
- Daftar CSV program dan screen lebih tahan config yang tidak sejajar: nama menjadi acuan, path/flag/ID yang hilang memakai default, kelebihan diabaikan, dan ID kosong di tengah tidak menggeser ID baris berikutnya.
- Slot, pin sel, dan reserved cell dibatasi 0–8; nilai di luar grid 3×3 diabaikan sehingga layout tidak membesar aneh.
- Gagal menyimpan config sekarang menampilkan pesan error dan membiarkan jendela tetap terbuka; untuk file read-only pesannya menyebutkan path dan atribut yang harus diubah. Tidak ada lagi pesan "Settings saved successfully" palsu.

## v1.2.2
- Tombol X kembali menyembunyikan jendela ke tray. Jendela juga tidak bisa di-resize atau dimaksimalkan lagi.
- Checkbox Enable dan Screen 1–4 langsung dipakai pada siklus berikutnya, tanpa perlu Save & Close.
- Menambah program di Keep Running otomatis membuat baris pasangannya di Arrange. Setelah itu, Enable dan Remove di kedua daftar berjalan sendiri-sendiri.
- Setiap program punya ID tetap, jadi menambah atau menghapus duplikat tidak membuat baris lain ikut terhapus atau berpindah.
- Opsi Clear this cell (leave empty) untuk mengosongkan satu sel tanpa mengubah bentuk grid.
- Rows dan Cols bisa diatur 1–3 dengan tombol -/+. Grid otomatis membesar kalau jumlah aplikasi tidak muat.
- Grid bisa disusun lebih dulu sebelum ada aplikasi, lalu aplikasi dipilih untuk mengisi sel yang tersedia.
- Reset Programs & Layout sekarang meminta konfirmasi dan mengembalikan pengaturan ke nilai awal.
- Ada peringatan Save / Don't Save / Cancel kalau jendela ditutup ke tray saat masih ada perubahan yang belum disimpan.
- Resolusi layar yang ditampilkan memakai piksel fisik, bukan ukuran yang sudah diskalakan.
- Watchdog mengenali aplikasi yang sudah berjalan sebelum TileKeeper dibuka, termasuk aplikasi ClickOnce, sehingga tidak menjalankannya berulang-ulang.
- Cukup satu double-click pada ikon tray untuk membuka jendela penuh, tanpa berkedip atau klik tambahan.
- Nomor sel tidak lagi bergeser saat baris di-uncheck. Baris lain tetap di selnya, dan baris yang di-uncheck menyisakan sel kosong.
- Aplikasi lain tidak lagi melebar mengisi sel milik baris yang di-uncheck.
- Mengklik checkbox tidak lagi mengubah checkbox baris lain yang sedang dipilih untuk Remove.
- Perubahan pin sel dan tombol Rows/Cols langsung terlihat di preview grid.
- Monitor yang tidak terdeteksi menonaktifkan kontrolnya, tetapi tata letak yang tersimpan tidak hilang saat monitor disambung lagi.
- Jendela yang dibuka dari tray tampil penuh setelah satu double-click, tanpa perlu klik kedua.

## v1.1.0
- Checkbox Enable untuk setiap aplikasi, terpisah antara daftar Keep Apps Running dan Arrange Windows.
- Tombol Check for updates dan Open release page di tab Display & Settings. Aplikasi hanya memeriksa rilis terbaru dan membuka halaman unduhan.
- Proteksi proses bisa diatur lewat opsi Process Protection. Default-nya aktif dan perlu restart setelah diubah.
- Antarmuka memakai bahasa Inggris yang lebih konsisten, termasuk nama tab dan tombol Save & Close serta Reset Programs & Layout.
- Karakter & pada label tidak lagi salah tampil.
- Checkbox AutoFit dan Borderless sekarang sejajar dengan sel grid.
- Daftar Screen dan grid map dirapikan agar tidak saling menimpa.
- GitHub Actions dikunci ke commit SHA dan izin token CI dibatasi.
- Kebijakan keamanan, privasi, dan kontribusi ditambahkan.
- Pengecualian SmartScreen di installer sekarang harus dipilih sendiri, tidak aktif diam-diam.

## v1.0.0
- Aplikasi tray untuk Windows yang berjalan di .NET Framework 4.8.
- Keep Running: program atau shortcut yang harus tetap hidup akan dibuka lagi kalau mati.
- Setiap jendela bisa ditempatkan di monitor dan sel grid yang sudah ditentukan. Maksimal 3x3 sel per monitor dan 4 monitor.
- Mode borderless, pencocokan berdasarkan argumen, dan pilihan memakai jendela terbesar.
- Dibuat untuk monitoring SCADA lewat VNC dan RDP, tetapi bisa dipakai untuk aplikasi apa pun yang jendelanya perlu tetap di tempat.
