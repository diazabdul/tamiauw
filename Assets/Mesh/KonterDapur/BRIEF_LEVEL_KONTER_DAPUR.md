# Brief Aset Level 2: "Konter Dapur" (Talenan), Maze Rivals (TAMIAUW)

Brief ini **menggantikan tema** `BRIEF_LEVEL_WASTAFEL.md`. Semua aturan teknis, denah, kamera, dan urutan kerja di brief itu **tetap berlaku** (bagian 1, 2, 4, 7, 8). Yang berubah hanya tema, daftar aset (bagian 5), dan awalan nama file: `wst_` menjadi **`ktr_`**. Step 0 (perbandingan konsep) **gugur**: keputusan tim sudah final.

## 1. Keputusan tema

- Papan permainan adalah **talenan kayu** di atas **konter dapur**. Kucing mendorong dan memiringkan talenan (kucing memang suka menyenggol barang di konter), jadi logika "kucing menggerakkan papan" masuk akal.
- Denah level **tidak berubah** (3 jalur berbentuk S, 24 × 16 unit, posisi seperti di brief lama bagian 5.1).
- Talenan yang miring. Konter, dinding, dan prop sekeliling diam.

## 2. Pemetaan elemen ke tema

| Elemen game | Di level ini |
|---|---|
| Papan (miring) | Talenan kayu besar |
| Pembatas jalur (2) | Pagar kayu kecil `Pagar_Modul` (dipakai ulang) |
| Penghalang jalur dekat (keran di brief lama) | **Karton susu** 1,6 × 2,4, tinggi 1,6 |
| Bumper (4) | **Kaleng tuna** terbalik, diameter 1,4, tinggi 0,7 |
| Lubang (4) | **Lubang potongan** di talenan (bagian dalam gelap, bibir kayu tipis) |
| Finish | **Mangkuk ikan** (`Mangkuk_Ikan`, dipakai ulang) di atas alas kain |
| Zona lengket (busa, 2x) | **Tepung** tertumpah |
| Zona licin (genangan) | **Minyak** tumpah (kuning keemasan, mengkilap) |
| Zona boost | Panah **jingga** terang (jalur pita) |
| Zona aliran (kipas) | **Air mengalir** (garis biru muda) |

Warna: kayu hangat, krem, biru lembut untuk air, aksen cerah (merah muda, kuning, jingga) hanya untuk hazard, bumper, dan finish. Papan tetap **mid-value** supaya bola putih jelas.

## 3. Aset yang dipakai ulang (hasil pengecekan file di repo)

Ukuran dari mesh mentah di FBX; periksa lagi di Unity karena objek bisa membawa skala sendiri.

| File | Ukuran terbaca | Keputusan |
|---|---|---|
| `Pagar_Modul.fbx` | modul 1 × 0,59 × 0,28; tiang tinggi 1,01 | **Pakai** sebagai pembatas. 20 modul = panjang 20, tinggi 0,59 (batas 1,0), tebal 0,28 (jejak 0,4 masih aman). |
| `Mangkuk_Ikan.fbx` | diameter 1,64, tinggi 0,48 | **Pakai** untuk finish, skala sekitar 1,3 supaya cukup besar di area 2,4 × 4,8. Pivot di pusat dasar dan tinggi maksimum 0,3 untuk bagian alas (mangkuk sendiri boleh lebih tinggi, tinjau saat diuji). |
| `Cangkir.fbx` | badan diameter 1,8, tinggi 2,5; tatakan diameter 3,1 | **Tidak cocok** jadi bumper (terlalu tinggi dan tidak bisa dipendekkan tanpa merusak bentuk). Pakai sebagai **dekorasi** di tepi konter. |
| `Piring.fbx` | diameter 4,0, tinggi 0,36 | **Dekorasi** di konter. |
| `Sendok.fbx` | panjang sekitar 2,2 | **Dekorasi** di konter. |
| `Bola_Miauw.fbx` | – | Bola. Tidak dibuat ulang. |
| `Meja_Kayu.fbx`, `Taplak.fbx` | – | Tidak dipakai. |

Catatan: file FBX di repo disimpan lewat Git LFS, jadi pastikan sudah di-pull sebelum dibuka.

## 4. Daftar aset yang harus dibuat

### Prioritas 1: gameplay (satu batch)

| File | Jumlah | Ukuran | Catatan |
|---|---|---|---|
| `ktr_board_talenan.fbx` | 1 | 24 × 16, tebal sekitar 0,3, bingkai luar 0,5 sampai 1 | Permukaan atas rata sempurna, pivot di tengah permukaan atas (y = 0). Gagang talenan boleh menonjol di luar bingkai, bukan di dalam area main. Tanpa dinding tinggi. |
| `ktr_bumper_kaleng.fbx` | 1 (dipakai 4x) | diameter 1,4, tinggi 0,6 sampai 0,9 | Kaleng tuna terbalik, tutup bulat jelas. Pivot di pusat dasar. |
| `ktr_wall_karton.fbx` | 1 | jejak 1,6 × 2,4, tinggi 1,6 | Karton susu, bentuk atap miring tidak menutupi bola. |
| `ktr_hole_cutout.fbx` | 1 (dipakai 4x) | diameter 2,0 | Dua mesh terpisah: cakram dalam gelap dan bibir kayu tipis (tinggi maksimum 0,05). |
| `ktr_finish_mat.fbx` | 1 | 2,4 × 4,8, tinggi maksimum 0,3 | Alas kain kotak-kotak untuk mangkuk ikan. Mangkuk memakai `Mangkuk_Ikan.fbx`. |
| `ktr_wall_divider` | 0 | – | Tidak dibuat: pakai `Pagar_Modul.fbx`. |

### Prioritas 1: tekstur zona (PNG alpha, 512 × 512)

| File | Bentuk | Tampilan |
|---|---|---|
| `ktr_zone_tepung.png` | lingkaran, radius 1,5 sampai 1,6 | Tumpahan tepung putih, tepi lembut berdebu, bintik halus. |
| `ktr_zone_minyak.png` | lingkaran, radius 2,0 | Genangan minyak kuning keemasan mengkilap, ada kilau putih. Harus beda dari air. |
| `ktr_zone_boost.png` | persegi panjang 2,6 × 2,2 | Panah jingga terang menunjuk ke atas gambar (+Z). |
| `ktr_zone_air.png` | persegi 4 × 4, mulus vertikal | Garis aliran air biru muda menunjuk ke atas gambar (+Z). Bisa digulung di Unity. |

### Prioritas 2: lingkungan (modul 4 × 4)

- Permukaan **konter** (marmer krem atau ubin) yang terlihat di sekeliling talenan.
- **Backsplash** keramik di belakang, tepi konter di depan, dan lantai jika terlihat.
- Satu atau dua hero piece, misalnya rak gantung dengan peralatan masak.
- Sisi kiri-kanan (sekitar 4 unit terluar) dibuat tenang dan kontras rendah karena tertutup panel HUD.

### Prioritas 3: dekorasi, efek, audio

- Prop: `Piring`, `Sendok`, `Cangkir` (dipakai ulang), ditambah toples, botol saus, telur, tomat, spons.
- Efek PNG alpha: `ktr_fx_debu_tepung`, `ktr_fx_percik`, `ktr_fx_riak`, `ktr_fx_jatuh` (flipbook 4 × 4, 16 frame).
- Audio opsional (0,2 sampai 1,0 detik): kaleng "tung" (bumper), tepung "puf", minyak "sret", jatuh ke lubang, boost "wush".

## 5. Aturan yang tetap sama dari brief lama

Skala 1 unit = diameter bola, sumbu Y ke atas, transform diterapkan (skala 1), arah panah +Z, FBX biner, 300 sampai 1500 segitiga untuk prop (papan dan backdrop sampai sekitar 5000), UV0 tanpa tumpang tindih, tekstur pangkat dua, PNG, tanpa lighting yang dibakar, pivot sesuai bagian 4.1, gaya low-poly bertekstur, dan checklist penerimaan di bagian 7.

## 6. Urutan kerja

1. Persetujuan brief ini.
2. Prioritas 1 sebagai satu batch (aset 3D dan tekstur zona), plus manifest dan contact sheet.
3. Prioritas 2, lalu prioritas 3.
