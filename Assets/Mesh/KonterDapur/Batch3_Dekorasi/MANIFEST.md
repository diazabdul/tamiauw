# Manifest batch prioritas 3: dekorasi dan efek

FBX biner, Y ke atas, posisi 0, rotasi 0, skala 1, shading datar, UV0 tanpa tumpang tindih, tekstur 256 tertanam dan tersedia sebagai PNG. Semua prop statis, pivot di pusat dasar (y = 0).

## Prop baru

| File | Ukuran X × Y × Z (unit) | Segitiga |
|---|---|---|
| `ktr_prop_botol_saus.fbx` | 1,2 × 3,0 × 1,2 | 288 |
| `ktr_prop_toples.fbx` | 1,4 × 1,6 × 1,4 | 288 |
| `ktr_prop_spons.fbx` | 2,0 × 0,7 × 1,4 | 24 |
| `ktr_prop_tomat.fbx` | 1,24 × 0,92 × 1,24 | 120 |
| `ktr_prop_telur.fbx` | 0,62 × 0,9 × 0,62 | 168 |

Spons hanya 24 segitiga (bentuk kotak, detail di tekstur).

## Posisi dekorasi (dipakai di `pratinjau_level_dekorasi.png`)

Semua di atas konter (y = -0,3), di jalur sempit antara papan (z = -8,6) dan backsplash (z = -10,5).

| Aset | Posisi (x, z) | Skala |
|---|---|---|
| `ktr_prop_botol_saus` | (-2,5, -9,6) | 1 |
| `ktr_prop_toples` | (-5, -9,6) | 1 |
| `ktr_prop_spons` | (-8, -9,6) | 1 |
| `ktr_prop_tomat` | (0,6, -9,7) | 1 |
| `ktr_prop_telur` | (-0,5, -9,3) dan (-1,2, -9,85) | 1 |
| `Cangkir.fbx` (dipakai ulang) | (10, -9,6) | 0,55 |
| `Piring.fbx` (dipakai ulang) | (-10,6, -9,6) | 0,45 |
| `Sendok.fbx` (dipakai ulang) | (12, -9,2) | 0,6 |

Cangkir, Piring, dan Sendok diperkecil supaya muat di jalur belakang tanpa menyentuh papan.

## Tekstur efek (PNG RGBA, untuk Particle System)

| File | Ukuran | Pakai untuk |
|---|---|---|
| `ktr_fx_debu_tepung.png` | 256 | Bola masuk zona tepung |
| `ktr_fx_percik.png` | 256 | Tetesan, biru muda; beri warna (tint) emas di Unity untuk minyak |
| `ktr_fx_riak.png` | 256 | Cincin melebar di zona air dan minyak (putih, beri tint di Unity) |
| `ktr_fx_jatuh.png` | 512, flipbook 4 × 4 (16 frame, 128 px) | Bola jatuh ke lubang. Texture Sheet Animation: Tiles 4 × 4 |

## Audio

Tidak dibuat. Suara yang dibangkitkan dengan kode di sini tidak akan layak dipakai; lebih baik pakai pustaka suara gratis (misalnya Kenney atau freesound) untuk: kaleng "tung", tepung "puf", minyak "sret", jatuh ke lubang, boost "wush".
