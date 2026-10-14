# Manifest batch prioritas 1: Konter Dapur

Semua FBX biner, Y ke atas, transform diterapkan (posisi 0, rotasi 0, skala 1), shading datar, UV0 tanpa tumpang tindih, tekstur tertanam di FBX dan juga tersedia sebagai PNG. Ukuran dibaca ulang dari isi FBX (koordinat Unity).

## Model

| File | Ukuran X × Y × Z (unit) | Segitiga | Tekstur | Pivot |
|---|---|---|---|---|
| `ktr_board_talenan.fbx` | 25,2 × 0,3 × 17,2 (area main 24 × 16 + bingkai 0,6) | 164 | `ktr_board_talenan.png` 1024 | Tengah permukaan atas, y = 0, badan ke bawah |
| `ktr_wall_karton.fbx` | 1,6 × 1,6 × 2,4 | 26 | `ktr_wall_karton.png` 512 | Pusat dasar, y = 0. Sisi depan (wajah kucing) menghadap +Z |
| `ktr_hole_cutout.fbx` (2 objek) | dalam: diameter 2,0, y = 0,006; bibir: diameter luar 2,24, tinggi 0,04 | 32 + 190 | `ktr_hole_cutout_dalam.png` 256, `ktr_hole_cutout_bibir.png` 256 (2 material) | Pusat, y = 0 |
| `ktr_finish_mat.fbx` | 2,4 × 0,04 × 4,8 | 116 | `ktr_finish_mat.png` 512 × 1024 | Pusat dasar, y = 0 |
| `../aset_uji/ktr_bumper_kaleng.fbx` | 1,4 × 0,7 × 1,4 | 400 | `ktr_bumper_kaleng.png` 512 | Pusat dasar, y = 0 |

Dipakai ulang tanpa diubah: `Pagar_Modul.fbx` (pembatas, 20 modul + tiang tiap 4 unit) dan `Mangkuk_Ikan.fbx` (finish, skala 1,3 di atas alas).

## Tekstur zona (PNG RGBA 512 × 512, untuk quad datar 0,02 di atas papan)

| File | Bentuk di game | Catatan |
|---|---|---|
| `ktr_zone_tepung.png` | lingkaran r 1,5 sampai 1,6 | Gumpalan tepung putih, tepi lembut berdebu |
| `ktr_zone_minyak.png` | lingkaran r 2,0 | Kuning keemasan mengkilap, tepi gelap tegas, ada tetesan |
| `ktr_zone_boost.png` | persegi panjang 2,6 × 2,2 | Panah jingga ke atas gambar (+Z) |
| `ktr_zone_air.png` | persegi 4 × 4 | Garis air ke atas gambar (+Z), mulus vertikal (periode 128 px), bisa digulung |

## Catatan

- `ktr_wall_karton` hanya 26 segitiga, di bawah rentang 300 sampai 1500 di brief. Bentuk kotaknya memang sederhana; detail ada di tekstur.
- Bibir lubang sedikit lebih lebar dari cakram (diameter 2,24). Fisika memakai cakram, jadi tidak berpengaruh.
- Gambar zona dibuat sedikit lebih kecil dari kanvas (tepi transparan), jadi skala quad perlu sedikit lebih besar dari radius fisika supaya pas. Di pratinjau dipakai faktor sekitar 1,1.
- Pratinjau: `pratinjau_level_kamera_game.png` (kamera 53°, 45° FOV, denah dari brief) dan `contact_sheet.png` (semua aset di samping bola 1 unit). Dirender di Blender Cycles, warna di Unity bisa sedikit berbeda.
- Skrip pembuat di `skrip/` (Python 3.13 + `bpy` 5.2 + Pillow).
