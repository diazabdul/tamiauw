# Penempatan Aset: Arena 1 Meja Dapur

**Proyek:** TAMIAUW: Bola vs Meja
**Engine:** Unity (desktop)
**Acuan:** desain kanvas "Arena Meja Dapur" (artboard *Arena 1: Meja Dapur, tampak atas* dan *Elemen arena*) serta 12 file aset 3D (.fbx)

---

## 1. Ringkasan

Dokumen ini menjelaskan di mana setiap aset 3D diletakkan di scene Unity agar arena Meja Dapur sama persis dengan desain 2D. Isinya:

1. Skala dan sistem koordinat
2. Daftar aset dan struktur folder
3. Hierarki scene
4. Tabel penempatan setiap aset (posisi, rotasi, skala, parent, collider)
5. Koordinat elemen gameplay (start, lubang, tepi terbuka, finish)
6. Pengaturan fisika
7. Langkah perakitan
8. Checklist pengecekan

---

## 2. Skala dan sistem koordinat

### 2.1 Skala

- **1 unit Unity = diameter bola Miauw.**
- Semua aset arena (meja, taplak, pagar, mangkuk) memakai **titik pusat yang sama**, yaitu tengah permukaan area main. Jadi aset arena cukup diletakkan di posisi lokal (0, 0, 0) di bawah satu objek induk, dan semuanya langsung sejajar.
- Konversi dari desain 2D: **1 px desain = 0,0231 unit** (lebar area main 1040 px = 24 unit).

| Ukuran | Nilai |
|---|---|
| Area main (taplak) | 24 × 11,08 unit |
| Papan meja termasuk bingkai | 25,66 × 12,74 unit |
| Lebar bingkai kayu | 0,83 unit |
| Tinggi permukaan meja dari lantai | 6 unit |
| Tinggi pagar | 0,59 unit |
| Diameter bola | 1 unit |

### 2.2 Konversi sumbu Blender ke Unity

Aset dibuat di Blender (Z ke atas) lalu diekspor ke FBX untuk Unity (Y ke atas). Rumus konversi yang dipakai di dokumen ini:

```
Unity (X, Y, Z) = ( -X_blender , Z_blender , -Y_blender )
```

Semua koordinat Unity di dokumen ini sudah dikonversi dengan rumus di atas.

> **Penting, cek dulu sebelum mengikuti tabel.** Di `Meja_Kayu.fbx` ada penanda `Titik_Start`. Setelah file diimpor, penanda ini seharusnya berada di **X = +10,62** (lokal terhadap meja). Kalau ternyata ada di **X = −10,62**, berarti importer Unity kalian tidak membalik sumbu X. Dalam kasus itu, **balik tanda semua nilai X** di tabel dokumen ini, dan tambahkan 180° pada rotasi Y untuk Tamy, Miauw, dan kamera.

### 2.3 Orientasi arena di Unity

```
                         −Z  (sisi jauh / atas di desain)
          ┌──────────────────────────────────────────────────┐
          │ FINISH                                     START │
   −X  ◄──│ (mangkuk)      ○ Lubang_1                 (bola) │──►  +X
 (Tamy)   │                                                  │   (dekorasi)
          │   ○ Lubang_3                                     │
          │                ○ Lubang_2                        │
          └──────────────────────────────────────────────────┘
                         +Z  (sisi dekat / bawah di desain, sisi kamera)
```

Di Unity, start berada di sisi **+X** dan finish di sisi **−X**. Susunan ini tampak seperti versi cermin dari desain 2D kalau dilihat dari atas dengan sumbu +X ke kanan. Kalau dilihat dari kamera utama (bagian 4.5), yang menghadap ke −Z dan dengan tangan kanan kamera mengarah ke −X, start akan tampak di kiri dan finish di kanan, sama seperti desain.

---

## 3. Daftar aset

### 3.1 File model

| No | File | Kategori | Isi utama |
|---|---|---|---|
| 1 | `Bola_Miauw.fbx` | Karakter | Cangkang kaca, 2 cincin, pintu, penanda `Miauw_Slot` |
| 2 | `Miauw.fbx` | Karakter | Badan Miauw dan 3 set mata (Normal, Senang, Panik) |
| 3 | `Tamy.fbx` | Karakter | Mesh, rangka 6 tulang, 6 animasi |
| 4 | `Meja_Kayu.fbx` | Arena | Papan, dinding lubang, kaki, dan 5 penanda |
| 5 | `Taplak.fbx` | Arena | Taplak berlubang (tekstur start dan finish sudah dilukis di taplak) |
| 6 | `Pagar_Level1.fbx` | Arena | 6 batang pagar dan 8 tiang yang sudah di posisinya |
| 7 | `Pagar_Modul.fbx` | Arena (cadangan) | Modul 1 unit dan 1 tiang, untuk arena lain |
| 8 | `Mangkuk_Ikan.fbx` | Arena | Mangkuk, pakan, ikan, dan animasi `Ikan_Lompat` |
| 9 | `Ikan.fbx` | Arena | Ikan mandiri dengan rangka dan animasi Diam, Lompat, Berputar |
| 10 | `Piring.fbx` | Dekorasi | Piring dan tulang ikan |
| 11 | `Cangkir.fbx` | Dekorasi | Cangkir kucing, isi cokelat, dan tatakan |
| 12 | `Sendok.fbx` | Dekorasi | Sendok logam dengan kepala kucing |

### 3.2 File tekstur

`Kayu_Serat.png`, `Kayu_Tua_Serat.png`, `Taplak_Kotak.png`, `Piring_Motif.png`, dan `Cangkir_Motif.png`. Tekstur ini sudah tertanam di FBX. Kalau di Unity tidak muncul, klik **Extract Textures** di tab Materials pada file FBX-nya.

### 3.3 Struktur folder Unity yang disarankan

```
Assets/
└── TAMIAUW/
    ├── Models/
    │   ├── Karakter/   Bola_Miauw.fbx, Miauw.fbx, Tamy.fbx
    │   ├── Arena/      Meja_Kayu.fbx, Taplak.fbx, Pagar_Level1.fbx, Pagar_Modul.fbx,
    │   │               Mangkuk_Ikan.fbx, Ikan.fbx
    │   └── Dekorasi/   Piring.fbx, Cangkir.fbx, Sendok.fbx
    ├── Textures/
    ├── Materials/
    ├── PhysicMaterials/  PM_Bola, PM_Taplak, PM_Pagar
    ├── Animators/        AC_Tamy, AC_Ikan
    ├── Prefabs/
    ├── Scripts/
    └── Scenes/           Arena1_MejaDapur.unity
```

---

## 4. Hierarki scene

```
Arena1_MejaDapur (scene)
├── Lingkungan
│   ├── Lantai                     (Plane)
│   ├── Directional Light
│   └── Main Camera
├── Meja_Kaki                      ← diam, TIDAK ikut miring
├── MejaPivot                      ← diputar sesuai controller 2 (pemain meja)
│   ├── Meja_Kayu                  (tanpa Meja_Kaki)
│   │   ├── Meja_Papan
│   │   ├── Meja_Lubang
│   │   ├── Titik_Start            (penanda)
│   │   ├── Titik_Finish           (penanda)
│   │   └── Trigger_Lubang_1..3    (penanda + trigger)
│   ├── Taplak
│   ├── Pagar_Level1
│   │   ├── Pagar_Kiri, Pagar_Kanan
│   │   ├── Pagar_Atas_1, Pagar_Atas_2
│   │   ├── Pagar_Bawah_1, Pagar_Bawah_2
│   │   └── Pagar_Tiang_Semua
│   ├── Mangkuk_Ikan               (di Titik_Finish)
│   │   ├── Mangkuk, Pakan
│   │   └── Ikan                   (Ikan.fbx, menggantikan ikan bawaan)
│   └── Zona_Finish                (BoxCollider trigger)
├── Bola_Miauw                     ← Rigidbody, digerakkan fisika (controller 1)
├── Miauw                          ← mengikuti posisi bola, tanpa rotasi
├── Tamy                           ← animasi mengikuti controller 2
├── Zona_Jatuh                     (BoxCollider trigger di bawah meja)
└── Dekorasi
    ├── Piring
    ├── Cangkir
    └── Sendok
```

**Aturan utama:** semua yang harus ikut miring menjadi anak dari `MejaPivot`. Bola, Miauw, Tamy, kaki meja, dekorasi, dan lingkungan **bukan** anak `MejaPivot`.

---

## 5. Tabel penempatan aset

Posisi ditulis sebagai (X, Y, Z) dalam unit Unity. "Lokal" berarti relatif terhadap parent-nya.

### 5.1 Lingkungan

| Objek | Parent | Posisi | Rotasi | Skala | Catatan |
|---|---|---|---|---|---|
| Lantai (Plane) | Lingkungan | (0, 0, 0) | (0, 0, 0) | (8, 1, 6) | Plane bawaan Unity (10 × 10) menjadi 80 × 60 unit. Warna krem kecokelatan. |
| Directional Light | Lingkungan | (0, 20, 0) | (50, −30, 0) | 1 | Intensity sekitar 1,1, dengan soft shadow. |
| Main Camera | Lingkungan | (0, 30, 18) | (53, 180, 0) | 1 | Melihat ke tengah meja (0, 6, 0). Field of View sekitar 45. Lihat 5.7. |

### 5.2 Meja (kaki dan papan dipisah)

| Objek | Parent | Posisi | Rotasi | Skala | Collider | Catatan |
|---|---|---|---|---|---|---|
| **MejaPivot** (Empty) | root | (0, 6, 0) | (0, 0, 0) | 1 | – | Titik putar kemiringan meja, tepat di tengah permukaan main. |
| Meja_Kayu | MejaPivot | lokal (0, 0, 0) | (0, 0, 0) | 1 | – | Setelah diletakkan, pindahkan anak `Meja_Kaki` keluar dari prefab (lihat baris berikut). |
| └ Meja_Papan | Meja_Kayu | lokal (0, 0, 0) | – | – | **Mesh Collider** (non-convex) | Bingkai kayu rata dengan permukaan taplak. |
| └ Meja_Lubang | Meja_Kayu | lokal (0, 0, 0) | – | – | – | Dinding gelap di dalam lubang, visual saja. |
| **Meja_Kaki** | root | (0, 6, 0) | (0, 0, 0) | 1 | Box Collider (opsional) | Dipindah ke root supaya kaki tetap diam saat papan miring. Posisinya sama dengan MejaPivot. |

### 5.3 Permukaan, pagar, dan finish

| Objek | Parent | Posisi lokal | Rotasi | Skala | Collider | Catatan |
|---|---|---|---|---|---|---|
| Taplak | MejaPivot | (0, 0, 0) | (0, 0, 0) | 1 | **Mesh Collider** + `PM_Taplak` | Mengisi cekungan 0,02 unit di papan. Tekstur start dan finish sudah ada di taplak. |
| Pagar_Level1 | MejaPivot | (0, 0, 0) | (0, 0, 0) | 1 | – | Semua batang sudah berada di atas bingkai. |
| └ 6 batang pagar | Pagar_Level1 | (bawaan) | – | – | **Box Collider** + `PM_Pagar` | Lihat tabel 5.3a. |
| └ Pagar_Tiang_Semua | Pagar_Level1 | (bawaan) | – | – | – (opsional Capsule) | 8 tiang berkenop pink. |
| Mangkuk_Ikan | MejaPivot | (−11,08, 0, 0) | (0, 0, 0) | 1 (boleh 1,3) | Capsule Collider pendek, atau Mesh Collider Convex | Posisi = penanda `Titik_Finish`. |
| └ Ikan bawaan | Mangkuk_Ikan | – | – | – | – | **Nonaktifkan** (diganti Ikan.fbx). |
| └ Ikan (Ikan.fbx) | Mangkuk_Ikan | (−0,05, 0,5, 0) | (0, 90, 0) | 1 | – | Berbaring di atas pakan, kepala menghadap ke arah datangnya bola (+X). Miringkan sedikit (sekitar 15–20°) supaya terlihat santai. Animator: Diam, lalu Lompat. |
| **Zona_Finish** (Empty) | MejaPivot | (−11,08, 0,5, 0) | (0, 0, 0) | 1 | **Box Collider**, Is Trigger, size (1,85; 1; 11,08) | Menutupi seluruh zona krem. Bola masuk berarti pemain bola menang. |

**Tabel 5.3a: posisi pagar** (lokal terhadap MejaPivot, sudah terpasang di prefab dan hanya untuk dicek)

| Pagar | Pusat lokal (X, Z) | Panjang | Arah |
|---|---|---|---|
| Pagar_Kiri (sisi start) | (+12,14, 0) | 11,36 | sejajar Z |
| Pagar_Kanan (sisi finish) | (−12,14, 0) | 11,36 | sejajar Z |
| Pagar_Atas_1 | (+8,84, −5,68) | 6,60 | sejajar X |
| Pagar_Atas_2 | (−7,46, −5,68) | 9,37 | sejajar X |
| Pagar_Bawah_1 | (+9,76, +5,68) | 4,76 | sejajar X |
| Pagar_Bawah_2 | (−6,07, +5,68) | 12,14 | sejajar X |

Nama "Kiri/Kanan/Atas/Bawah" mengikuti desain 2D. Tinggi semua pagar 0,59 unit, dengan alas di Y = 0 lokal.

### 5.4 Lubang (trigger jatuh)

Penanda `Trigger_Lubang_1..3` sudah ada di `Meja_Kayu`. Tambahkan collider trigger di setiap penanda.

| Penanda | Posisi lokal (terhadap MejaPivot) | Radius lubang | Collider yang ditambahkan |
|---|---|---|---|
| Trigger_Lubang_1 | (+1,85, −0,6, −2,54) | 0,83 | Capsule/Sphere Collider, Is Trigger, radius 0,8 |
| Trigger_Lubang_2 | (+1,85, −0,6, +2,54) | 0,83 | Capsule/Sphere Collider, Is Trigger, radius 0,8 |
| Trigger_Lubang_3 | (−5,31, −0,6, 0) | 0,92 | Capsule/Sphere Collider, Is Trigger, radius 0,9 |

Trigger berada di **bawah** permukaan (Y = −0,6), jadi baru aktif setelah bola benar-benar masuk lubang.

### 5.5 Karakter

| Objek | Parent | Posisi (world) | Rotasi | Skala | Komponen | Catatan |
|---|---|---|---|---|---|---|
| **Bola_Miauw** | root | (10,62, 6,5, 0) | (0, 0, 0) | 1 | Rigidbody (Mass 1, Drag 0,3, Angular Drag 0,5, Interpolate), **Sphere Collider** radius 0,5, `PM_Bola` | Posisi = `Titik_Start` + 0,5 ke atas. **Bukan** anak MejaPivot. Ubah material `Bola_Kaca` ke Transparent. |
| **Miauw** | root | (10,62, 6,5, 0) | (0, −90, 0) | 1 | Script `IkutiBola` (salin posisi bola di `LateUpdate`) | Wajah menghadap arah finish (−X). Aktifkan `Mata_Normal`, nonaktifkan `Mata_Senang` dan `Mata_Panik`. |
| **Tamy** | root | (−16,3, 0, 0) | (0, 90, 0) | 5,45 | Animator `AC_Tamy` (Rig: Generic) | Berdiri di lantai di sisi finish, menghadap meja (+X). Cakarnya bertumpu di bingkai meja (Y ≈ 6). |

**Pengaturan Animator Tamy**
- Blend Tree 1D berisi Miring_Kiri, Idle, dan Miring_Kanan, dengan parameter `Kemiringan` bernilai −1 sampai 1 dari controller 2.
- Trigger `Guncang`, `Menang`, dan `Kalah`.

### 5.6 Zona jatuh

| Objek | Parent | Posisi | Skala / Size | Collider | Catatan |
|---|---|---|---|---|---|
| Zona_Jatuh (Empty) | root | (0, 3, 0) | size (80, 1, 60) | Box Collider, Is Trigger | Menangkap bola yang jatuh dari tepi terbuka sebelum menyentuh lantai. Bola lalu di-respawn di `Titik_Start`. |

### 5.7 Dekorasi

Posisi dekorasi mengikuti desain 2D, yaitu di sisi kiri meja (sisi start). Di 3D, dekorasi diletakkan di lantai di sisi +X.

| Objek | Parent | Posisi (world) | Rotasi | Skala | Collider | Catatan |
|---|---|---|---|---|---|---|
| Piring | Dekorasi | (17, 0, 3,5) | (0, 20, 0) | 1 | – | Dengan tulang ikan di atasnya. |
| Cangkir (dengan tatakan) | Dekorasi | (18,5, 0, 8) | (0, −20, 0) | 1 | – | Wajah kucing (+Z) menghadap kamera. |
| Sendok | Dekorasi | (15,5, 0, 9) | (0, 35, 0) | 1 | – | Material logam: Metallic 1, Smoothness 0,8. |

Dekorasi hanya visual: tidak diberi collider dan bukan anak MejaPivot.

### 5.8 Kamera (rincian)

| Opsi | Posisi | Rotasi | Kegunaan |
|---|---|---|---|
| **Kamera utama** (disarankan) | (0, 30, 18) | (53, 180, 0) | Tampak tiga perempat dari atas. Seluruh meja, Tamy, dan lubang terlihat jelas. |
| Kamera atas (opsional) | (0, 40, 0,01) | (90, 180, 0) | Sama persis dengan artboard desain tampak atas. Cocok untuk debug atau tangkapan layar laporan. |

Kalau layar terasa terlalu jauh, turunkan Field of View ke sekitar 40, atau geser kamera ke (0, 26, 15).

---

## 6. Koordinat elemen gameplay

Tabel acuan yang menghubungkan desain 2D, Blender, dan Unity (lokal terhadap MejaPivot).

| Elemen | No. di desain | Desain 2D (px) | Blender (X, Y) | Unity lokal (X, Z) | Ukuran |
|---|---|---|---|---|---|
| Titik start | 1 | (60, 240) | (−10,62, 0) | (+10,62, 0) | lingkaran r ≈ 1 |
| Tepi terbuka atas | 2 | x 280–640, y 0 | X −5,54 s/d 2,77, Y +5,54 | X −2,77 s/d +5,54, Z −5,54 | panjang 8,31 |
| Tepi terbuka bawah | 3 | x 200–520, y 480 | X −7,38 s/d 0, Y −5,54 | X 0 s/d +7,38, Z +5,54 | panjang 7,38 |
| Lubang_1 | 4 | (440, 130) r 36 | (−1,85, 2,54) | (+1,85, −2,54) | r 0,83 |
| Lubang_2 | 4 | (440, 350) r 36 | (−1,85, −2,54) | (+1,85, +2,54) | r 0,83 |
| Lubang_3 | 5 | (750, 240) r 40 | (5,31, 0) | (−5,31, 0) | r 0,92 |
| Zona finish (mangkuk) | 6 | x 960–1040 | X 10,15 s/d 12 | X −12 s/d −10,15 | lebar 1,85 |
| Pagar | 7 | (lihat desain) | (lihat 5.3a) | (lihat 5.3a) | tinggi 0,59 |
| Jalur aman | 8 | garis hijau | – | – | 15–25 detik tanpa gangguan |

Kolom "No. di desain" merujuk ke penanda bernomor pada artboard *Arena 1: Meja Dapur*.

---

## 7. Pengaturan fisika

### 7.1 Physic Material

| Nama | Dipasang di | Dynamic Friction | Static Friction | Bounciness | Friction Combine | Bounce Combine |
|---|---|---|---|---|---|---|
| `PM_Bola` | Sphere Collider bola | 0,4 | 0,4 | 0,3 | Average | Average |
| `PM_Taplak` | Mesh Collider taplak | 0,5 | 0,5 | 0 | Average | Minimum |
| `PM_Pagar` | Box Collider pagar | 0,1 | 0,1 | 0,5 | Minimum | Maximum |

### 7.2 Kemiringan meja

- Batas kemiringan MejaPivot: **±15°** pada sumbu X dan Z.
- Perubahan kemiringan dibuat bertahap (misalnya `Quaternion.RotateTowards`, sekitar 40°/detik), bukan langsung melompat. Ini sesuai konsep "meja terasa berat".
- Putar MejaPivot lewat `Rigidbody.MoveRotation` pada Rigidbody **kinematic** yang dipasang di MejaPivot. Dengan cara ini, bola ikut terdorong dengan benar dan tidak menembus taplak.
- Dorongan dari kemiringan meja sekitar **65%** dari tenaga maksimal bola (sesuai keseimbangan di konsep game).

### 7.3 Layer dan collision (disarankan)

| Layer | Objek |
|---|---|
| `Bola` | Bola_Miauw |
| `Arena` | Meja_Papan, Taplak, pagar, mangkuk |
| `Trigger` | Trigger_Lubang_1..3, Zona_Finish, Zona_Jatuh |
| `Dekorasi` | Piring, Cangkir, Sendok, Tamy, Meja_Kaki |

Di *Project Settings → Physics → Layer Collision Matrix*, matikan tabrakan antara `Bola` dan `Dekorasi`. Dengan begitu, bola yang jatuh tidak tersangkut di kaki meja atau di badan Tamy.

---

## 8. Langkah perakitan

1. **Impor semua FBX.**
   - Karakter animasi (`Tamy.fbx`, `Ikan.fbx`, `Mangkuk_Ikan.fbx`): tab Rig, set Animation Type ke **Generic**.
   - Ganti nama clip animasi, lalu centang *Loop Time* untuk Idle (Tamy), Diam, dan Berputar (Ikan).
   - Klik *Extract Textures* dan *Extract Materials* bila perlu.
2. **Buat lingkungan:** Lantai, Directional Light, dan Main Camera sesuai tabel 5.1.
3. **Buat `MejaPivot`** (Empty) di (0, 6, 0). Tambahkan Rigidbody dengan *Is Kinematic* aktif.
4. **Masukkan `Meja_Kayu`** sebagai anak MejaPivot di posisi lokal (0, 0, 0). Unpack prefab, lalu **pindahkan `Meja_Kaki` ke root** dan set posisinya ke (0, 6, 0).
5. **Cek sumbu (bagian 2.2).** Pilih `Titik_Start` dan pastikan posisi lokalnya X = +10,62. Kalau −10,62, balik tanda X di semua tabel.
6. **Masukkan `Taplak` dan `Pagar_Level1`** sebagai anak MejaPivot di posisi lokal (0, 0, 0).
7. **Masukkan `Mangkuk_Ikan`** di posisi `Titik_Finish`. Nonaktifkan ikan bawaannya, lalu masukkan `Ikan.fbx` sebagai penggantinya.
8. **Tambahkan collider:**
   - Meja_Papan dan Taplak: Mesh Collider.
   - 6 batang pagar: Box Collider.
   - Mangkuk: Capsule Collider.
   - Trigger_Lubang_1..3: Sphere/Capsule dengan *Is Trigger*.
9. **Buat `Zona_Finish`** (anak MejaPivot) dan **`Zona_Jatuh`** (root) sesuai tabel 5.3 dan 5.6.
10. **Pasang karakter:**
    - `Bola_Miauw` di (10,62; 6,5; 0), lengkap dengan Rigidbody dan Sphere Collider.
    - `Miauw` di posisi yang sama, dengan script `IkutiBola`.
    - `Tamy` di (−16,3; 0; 0), rotasi Y 90, skala 5,45.
11. **Pasang dekorasi** sesuai tabel 5.7.
12. **Buat Physic Material** (bagian 7.1) dan pasang di collider yang sesuai.
13. **Atur Layer Collision Matrix** (bagian 7.3).
14. **Simpan** sebagai prefab `Arena1_MejaDapur` dan scene `Arena1_MejaDapur.unity`.

---

## 9. Checklist pengecekan

Jalankan Play Mode, lalu cek satu per satu:

- [ ] Bola muncul di lingkaran start (hijau, dengan jejak kaki) dan tidak menembus taplak.
- [ ] Miauw berada di dalam bola dan tidak ikut berguling.
- [ ] Saat MejaPivot dimiringkan, meja, taplak, pagar, dan mangkuk ikut miring bersama. Kaki meja, Tamy, dan dekorasi tetap diam.
- [ ] Bola tertahan oleh pagar dan memantul.
- [ ] Bola bisa jatuh di dua tepi terbuka (garis merah di desain): sisi −Z di X −2,77 s/d 5,54, dan sisi +Z di X 0 s/d 7,38.
- [ ] Bola bisa masuk ke ketiga lubang, lalu trigger lubang aktif dan bola muncul lagi di start.
- [ ] Bola yang jatuh dari tepi terbuka mengenai `Zona_Jatuh` dan muncul lagi di start.
- [ ] Bola yang masuk zona krem mengaktifkan `Zona_Finish`. Ikan memainkan animasi Lompat, dan Tamy memainkan animasi Kalah.
- [ ] Cakar Tamy tepat berada di bingkai meja di sisi finish.
- [ ] Dari kamera utama, start tampak di kiri dan finish di kanan, sama seperti desain 2D.
- [ ] Semua tekstur tampil: serat kayu, taplak kotak-kotak, motif piring, dan motif cangkir.

---

## 10. Catatan tambahan

- **Skala dunia.** Bola berdiameter 1 unit (1 meter di fisika Unity) dengan meja sepanjang sekitar 25 meter. Kalau gerakan bola terasa terlalu lambat atau berat, naikkan gaya dari controller atau gravitasi (misalnya −15), bukan mengubah skala aset. Mengubah skala aset akan merusak kesejajaran semua koordinat di dokumen ini.
- **Aset cadangan.** `Pagar_Modul.fbx` tidak dipakai di arena ini. Simpan untuk arena berikutnya (Gudang Kardus, Rak Kulkas, dan seterusnya).
- **Mengganti tata letak lubang.** Posisi lubang di taplak dan di papan meja harus selalu sama. Kalau ingin mengubahnya, kedua model perlu dibuat ulang bersama-sama.
