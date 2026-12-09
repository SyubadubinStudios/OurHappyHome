# Paket Google Play · Our Happy Home

Semua yang perlu diunggah ke Play Console untuk rilis pertama di Android.

| Bagian Play Console | Bahan | Catatan |
|---|---|---|
| Rilis → Produksi / Pengujian tertutup | `artifacts/OurHappyHome-<versi>.aab` | Dibuat oleh `installer/android/build-android.sh` |
| Listing toko utama (id-ID) | [listing-id.md](listing-id.md) | Nama, deskripsi singkat & lengkap, catatan rilis |
| Terjemahan (en-US) | [listing-en.md](listing-en.md) | |
| Ikon aplikasi 512 × 512 | `graphics/icon-512.png` | PNG 32-bit, ≤ 1 MB |
| Feature graphic 1024 × 500 | `graphics/feature-graphic-1024x500.png` | |
| Screenshot ponsel & tablet 7"/10" | `graphics/screenshots/*.png` | 1920 × 1200, diambil di tablet Android sungguhan |
| Kebijakan privasi | [privacy-policy.md](privacy-policy.md) | Terbitkan di URL publik, isi tanggal & email dulu |
| Konten aplikasi (Data safety, rating, target audiens, iklan) | [app-content.md](app-content.md) | Jawaban kuesioner |
| Detail toko → kontak | (pemilik akun) | Email wajib |

## Langkah

1. **Akun pengembang** Google Play (sekali bayar USD 25) atas nama Syubadubin Studios. Akun pribadi baru
   wajib menjalankan **pengujian tertutup dengan minimal 12 penguji selama 14 hari** sebelum boleh rilis
   ke produksi.
2. **Buat aplikasi** di Play Console: nama *Our Happy Home*, bahasa default Indonesia, Game, Gratis.
3. **Bangun AAB bertanda tangan:**

   ```bash
   export OHH_KEYSTORE=~/.ourhappyhome-signing/upload.jks
   export OHH_KEYSTORE_PASSWORD="$(cat ~/.ourhappyhome-signing/upload-password.txt)"
   bash installer/android/build-android.sh 1.5.0
   ```

   Naikkan `<ApplicationVersion>` (versionCode) di `src/OurHappyHome.Android/OurHappyHome.Android.csproj`
   sebelum setiap unggahan.
4. **Play App Signing:** biarkan Google membuat kunci penandatanganan aplikasi. File `upload.jks` adalah
   **kunci unggah**. Simpan cadangannya bersama kata sandinya di tempat aman, di luar repo. Kalau hilang,
   kunci unggah bisa di-reset lewat dukungan Play, tapi prosesnya beberapa hari.
5. Isi **listing**, **grafis**, **konten aplikasi**, lalu unggah AAB ke *Pengujian tertutup* dulu.
6. **Batasi perangkat** di *Katalog perangkat*. Lihat bagian "Android → Syarat perangkat" di
   [docs/installer.md](../../docs/installer.md).

## Membuat ulang grafis

Ikon dan feature graphic dipotong dari `art/concept/key-art.png`. Screenshot diambil dengan
`adb exec-out screencap -p` dari tablet 1920 × 1200 (MatePad SE 11", kualitas Tinggi) saat game berjalan.
