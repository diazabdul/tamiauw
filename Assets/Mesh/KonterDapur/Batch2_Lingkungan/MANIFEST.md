# Manifest batch prioritas 2: lingkungan Konter Dapur

FBX biner, Y ke atas, posisi 0, rotasi 0, skala 1, shading datar, UV0 tanpa tumpang tindih, tekstur tertanam dan tersedia sebagai PNG. Semua bagian ini **diam** (tidak ikut miring).

## Model

| File | Ukuran X × Y × Z (unit) | Segitiga | Tekstur | Pivot |
|---|---|---|---|---|
| `ktr_env_konter.fbx` | 4 × 0,4 × 4 (modul ubin) | 12 | `ktr_env_konter.png` 512, terrazzo krem, bisa disambung | Tengah permukaan atas, y = 0 |
| `ktr_env_backsplash.fbx` | 4 × 4 × 0,2 (modul ubin) | 12 | `ktr_env_backsplash.png` 512, ubin subway hijau mint, bisa disambung | Tengah bawah sisi depan; sisi depan menghadap +Z |
| `ktr_env_rak_bumbu.fbx` (hero) | 6 × 2,2 × 1,2 | 588 | `ktr_env_rak_bumbu.png` 512 | Pusat dasar, y = 0; bagian terbuka menghadap +Z |

## Penempatan (dipakai di `pratinjau_level_lengkap.png`)

Papan di (0, 0, 0), jadi bagian bawah papan ada di y = -0,3.

| Aset | Posisi | Jumlah |
|---|---|---|
| `ktr_env_konter` | x = -22 sampai 22 (langkah 4), z = -8,5 sampai 11,5 (langkah 4), y = -0,3 | 12 × 6 = 72 |
| `ktr_env_backsplash` | x = -22 sampai 22 (langkah 4), y = -0,3, z = -10,5 | 12 |
| `ktr_env_rak_bumbu` | (5, -0,3, -9,9) | 1 |

## Catatan dari kamera game (53°, 45° FOV)

- Bagian bawah layar berakhir sekitar z = 9, jadi **sisi depan konter dan lemari tidak terlihat**. Karena itu tidak ada aset tepi depan.
- Di belakang papan hanya terlihat sekitar 3 unit tinggi backsplash. Ubin setinggi 4 cukup satu baris.
- Rak bumbu ditaruh agak ke tengah (x = 2 sampai 8) supaya tidak tertutup panel HUD dan tidak menutupi area main.
- Pipa dari brief lama tidak dipakai karena tema tidak lagi wastafel.
- Ubin konter dan backsplash hanya 12 segitiga per modul. Detailnya ada di tekstur.
