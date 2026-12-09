# Play Console · Konten aplikasi

Jawaban yang disarankan untuk bagian **Kebijakan → Konten aplikasi**. Semuanya berdasarkan kode di repo ini.
Periksa kembali sebelum mengirim, karena jawaban di sini ikut dinilai Google.

## Kebijakan privasi

URL publik ke `store/play/privacy-policy.md`, misalnya halaman file di GitHub atau GitHub Pages. Isi
tanggal dan email kontak dulu.

## Iklan

**Tidak**, aplikasi tidak berisi iklan.

## Akses aplikasi

**Semua fungsi tersedia tanpa akses khusus** (tanpa login).

## Keamanan Data (Data safety)

| Pertanyaan | Jawaban |
|---|---|
| Apakah aplikasi mengumpulkan atau membagikan jenis data pengguna yang wajib dilaporkan? | **Tidak** |
| Apakah semua data pengguna dienkripsi saat dikirim? | Tidak berlaku, karena tidak ada data yang dikirim |
| Apakah pengguna bisa meminta data dihapus? | Tidak berlaku. Data hanya ada di perangkat dan terhapus dengan *Hapus data* atau hapus instalasi |

Dasar: manifest tanpa `INTERNET` dan tanpa izin berbahaya (izin yang tersisa hanya
`DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` bawaan AndroidX); tidak ada SDK analitik, iklan, atau
crash reporting. Cadangan otomatis Android (`allowBackup`) dilakukan Google, bukan pengembang, jadi tidak
dilaporkan sebagai pengumpulan data.

## Rating konten (kuesioner IARC)

- Kategori: **Game**
- Kekerasan: **tidak ada**. Tidak ada pertarungan, senjata, darah, atau cedera. Bahaya (kebakaran kecil,
  ular, babi hutan, pencuri) berakhir dengan status *Butuh Bantuan / Terjebak / Lemas* lalu
  diselamatkan.
- Unsur menakutkan: **ya, ringan**. Ada badai petir dengan kilat, listrik padam (gelap), kebakaran kecil,
  dan orang asing mencurigakan di depan pintu. Semuanya tanpa gambar seram dan bisa dikurangi lewat
  *Intensitas darurat dikurangi*.
- Bahasa kasar, konten seksual, narkoba, alkohol, tembakau, perjudian: **tidak ada**.
- Interaksi antarpengguna, berbagi lokasi, pembelian digital: **tidak ada**.
- Hasil yang diperkirakan: semua umur atau 7+, tergantung penilaian unsur menakutkan. Hasil akhir
  ditentukan oleh IARC.

## Target audiens dan konten

- Kelompok usia: **6–8, 9–12, 13–15, 16–17, 18+**. Game dirancang agar bisa dimainkan anak (lihat
  dokumen desain); usia 5 ke bawah tidak dipilih karena game butuh membaca.
- Karena anak termasuk target, aplikasi masuk **Kebijakan Keluarga Google Play**. Syarat utamanya sudah
  terpenuhi: tanpa iklan, tanpa pengumpulan data, tanpa login, ada kebijakan privasi, konten ramah anak.
- **Disetujui Guru (Teacher Approved)**: opsional, tidak perlu diajukan.

## Aplikasi berita, pelacakan kontak/COVID-19, aplikasi pemerintah, fitur keuangan, kesehatan

Semua **tidak**.

## Kontak pengembang (Detail toko)

Email (wajib), situs web (opsional, misalnya halaman GitHub repo), telepon (opsional). Diisi pemilik akun.
