# Rencana Implementasi: Fisika Bola 2D di Bidang Meja

## 0. Status (diperbarui setelah implementasi)

Fase 1–5 sudah dikode. **Belum diuji di Unity**, jadi centang di bagian 7 masih kosong.

Perbedaan dari rencana awal:
- **Lubang dan finish memakai tes geometri**, bukan trigger Physics2D. Di `BallController.FixedUpdate`, bola jatuh kalau pusatnya berada dalam `radius lubang - holeFallMargin`, dan finish terpicu kalau bola menyentuh kotak `FinishZone` (sumbu y diabaikan). `Plane2DTrigger.cs` dengan sendirinya tidak dibuat. Physics2D hanya dipakai untuk pagar dan bola.
- **Pagar dicerminkan sebagai `PolygonCollider2D`** dari convex hull footprint 8 sudut BoxCollider, bukan `BoxCollider2D`. Ini kebal terhadap rotasi dan skala bawaan FBX.
- **`Hole.cs` dan `HoleTrigger.cs` tidak dihapus**, karena mungkin masih dirujuk scene lama (`Arena1_MejaDapur`). Aman dihapus manual setelah dicek.
- `ballSpawnPosition` dibaca sebagai posisi **lokal meja** (x dan z). Nilai y diabaikan.
- Level lama perlu **Build All Scenes** agar mendapat marker. Bootstrapper tidak perlu di-rebuild.

File baru: `TableSurface`, `TableWall`, `TableHole`, `Plane2DWorld`. File diubah: `BallController` (ditulis ulang), `RoundManager`, `FinishZone`, `GameConfig`, `TableController`, `TestBallRespawn`, `SceneBuilderLevel`, `SceneBuilderControllerTest`.

## 1. Tujuan

Bola **tidak mungkin tembus** permukaan meja dan **tidak mungkin memantul** secara vertikal, berapa pun kecepatan dan sudut gerak meja.

Caranya: pergerakan bola di atas meja tidak lagi dihitung oleh fisika 3D. Pergerakannya disimulasikan sebagai masalah 2D di bidang meja, lalu visual bola ditempelkan ke permukaan meja. Fisika 3D hanya dipakai saat bola **jatuh** (masuk lubang atau keluar dari tepi meja).

Kriteria berhasil:
- Meja digerakkan secepat dan seekstrem apa pun (keyboard on/off cepat, gyro dikocok), bola tetap di permukaan.
- Bola hanya keluar dari meja lewat lubang atau celah di tepi meja.
- Rasa permainan (berat bola, kecepatan, boost) bisa di-tuning sampai mirip atau lebih baik dari sekarang.

## 2. Konsep Inti

### 2.1 Ruang bidang meja (plane space)

Semua perhitungan bola memakai **koordinat lokal `MejaPivot`**:

| Lokal 3D (MejaPivot) | Plane 2D |
|---|---|
| `x` | `x` |
| `z` | `y` |
| `y` | tidak dipakai, selalu `tinggiPermukaan + radiusBola` |

Rotasi meja tidak memengaruhi koordinat ini. Bola di posisi plane `(3, -2)` selalu berada di titik yang sama di atas papan, apa pun sudut mejanya.

### 2.2 Dunia Physics2D tersembunyi

- Saat level dimuat, dibuat root `[Plane2D]` yang **tidak berputar** dan tidak menjadi child meja. Isinya cermin 2D dari level:
  - pagar → `BoxCollider2D`
  - lubang → `CircleCollider2D` (trigger)
  - finish → `BoxCollider2D` (trigger)
- Bola punya `Rigidbody2D` + `CircleCollider2D` di dunia 2D ini.
- Physics2D terpisah dari Physics 3D, jadi kedua dunia tidak saling bertabrakan.

### 2.3 Gravitasi dari kemiringan

`Rigidbody2D.gravityScale = 0`. Setiap `FixedUpdate`, gravitasi dunia diubah ke ruang lokal meja, lalu komponen yang sejajar bidang dipakai sebagai gaya:

```csharp
Vector3 gLocal = Quaternion.Inverse(table.rotation) * Physics.gravity;
Vector2 gPlane = new Vector2(gLocal.x, gLocal.z) * config.planeGravityScale;
rb2d.AddForce(gPlane * rb2d.mass);
```

Komponen tegak lurus bidang (`gLocal.y`) dibuang. Itulah yang membuat bola "menempel": tidak ada gaya yang bisa mengangkat atau menembuskan bola.

Akibat penting: **kecepatan rotasi meja tidak memengaruhi bola**. Yang berpengaruh hanya sudut meja saat itu. Tidak ada lagi meja yang "menabrak" bola.

### 2.4 Visual bola

Objek bola 3D (`Bola_Miauw`) menjadi **visual** selama di atas meja:

```csharp
Vector2 p = posisi bola di plane (dari transform Rigidbody2D yang sudah di-interpolasi);
ball.position = table.TransformPoint(new Vector3(p.x, surfaceHeight + radius, p.y));
```

Ini dihitung di `LateUpdate`, dari transform meja yang sama yang dipakai untuk merender meja. Jadi secara visual bola selalu tepat di permukaan, tanpa celah atau jitter.

Rotasi menggelinding dihitung dari perpindahan per frame: sumbu = `cross(table.up, delta)`, sudut = `|delta| / radius`.

`Miauw` (`IkutiBola`) tetap mengikuti transform bola dan tidak perlu diubah.

## 3. State Bola

```
            masuk lubang / keluar tepi meja
  OnTable ──────────────────────────────────▶ Falling
     ▲                                          │
     │  ResetTo(spawn)                          │ kena Zona_Jatuh (FallZone 3D)
     └──────────────── Respawning ◀─────────────┘
```

| State | Rigidbody2D | Rigidbody 3D | Collider 3D bola |
|---|---|---|---|
| **OnTable** | aktif (`simulated = true`) | kinematic | nonaktif |
| **Falling** | `simulated = false` | non-kinematic, gravitasi dunia | aktif sebagai **trigger** |
| **Respawning** | `simulated = false` | kinematic | nonaktif |

Detail transisi **OnTable → Falling**:
- Kecepatan awal 3D = kecepatan plane yang diubah ke dunia (`table.TransformDirection(new Vector3(v.x, 0, v.y))`).
- Collider bola dibuat trigger supaya bola jatuh bersih melewati lubang tanpa tersangkut bibir mesh. Rim tidak disimulasikan; ini disengaja.
- Event kalah tetap datang dari `Zona_Jatuh` (FallZone 3D catch-all), jadi animasi jatuh terlihat sebelum nyawa berkurang.

Collider 3D bola dimatikan saat **OnTable** supaya trigger 3D (finish, zona jatuh) tidak terpicu dua kali oleh visual bola.

## 4. Marker Level (authoring tetap di 3D)

Level tetap disusun di 3D seperti sekarang. Komponen marker kecil memberi tahu sistem bagian mana yang dicerminkan ke 2D. **Cermin 2D dibangun otomatis saat runtime** (saat level dimuat), jadi tidak ada langkah "generate" manual dan tidak mungkin tidak sinkron.

| Komponen baru | Dipasang di | Dipakai untuk |
|---|---|---|
| `TableSurface` | `MejaPivot` | Tinggi permukaan (`surfaceHeight`) dan area permukaan (rect `size` + `center`). Bola yang pusatnya keluar dari rect → Falling |
| `TableWall` | objek pagar yang punya `BoxCollider` | Dicerminkan jadi `BoxCollider2D` |
| `TableHole` | titik pusat lubang | `radius` lubang → `CircleCollider2D` trigger |
| `FinishZone` (sudah ada) | `Zona_Finish` | `BoxCollider`-nya dicerminkan jadi trigger 2D; event `onBallFinish` tetap sama |

Semua marker menggambar **Gizmo** di Scene view supaya area 2D-nya terlihat saat mengedit level.

Batasan authoring:
- Pagar hanya boleh **berputar di sumbu Y** relatif terhadap meja (pagar labirin biasa). Pagar miring atau melengkung tidak didukung oleh `BoxCollider2D`. Pagar melengkung bisa disusun dari beberapa box.
- **Permukaan meja harus datar.** Lihat bagian 9.

Ambang jatuh lubang: trigger 2D lubang memakai radius `radiusLubang - radiusBola`, sehingga bola baru jatuh ketika **pusatnya** sudah di atas lubang. Nilai ini bisa diatur lewat `holeFallMargin` di `GameConfig`.

## 5. Perubahan per File

### File baru

| File | Isi |
|---|---|
| `Scripts/Gameplay/TableSurface.cs` | Marker + gizmo; `surfaceHeight`, `center`, `size`; helper `WorldToPlane` / `PlaneToWorld` |
| `Scripts/Gameplay/TableWall.cs` | Marker kosong + gizmo |
| `Scripts/Gameplay/TableHole.cs` | Marker `radius` + gizmo |
| `Scripts/Gameplay/Plane2DWorld.cs` | Membangun root `[Plane2D]` dari marker; menyimpan referensi trigger; dibersihkan saat level di-unload |
| `Scripts/Gameplay/Plane2DTrigger.cs` | Dipasang di trigger 2D; meneruskan event ke bola (lubang) atau ke `FinishZone.onBallFinish` |

### File yang diubah

| File | Perubahan |
|---|---|
| `BallController.cs` | Ditulis ulang: state machine (bagian 3), simulasi 2D (dorong, boost, batas kecepatan di `Rigidbody2D`), sinkron visual di `LateUpdate`, `BeginFall()`, `ResetTo(Vector2 planePos)`, `Freeze()`. `SetTableTransform` diganti `BindTable(TableSurface, Plane2DWorld)`. `surfaceGravity` dihapus |
| `RoundManager.cs` | `OnLevelLoaded`: bangun `Plane2DWorld`, bind bola. `ResetBall` / respawn / `SetGameFrozen` memakai `ballController.ResetTo` dan `Freeze` (tidak lagi menyentuh `Rigidbody` langsung). `OnLevelUnloading`: hapus `[Plane2D]` |
| `LevelData.cs` | Spawn bola dibaca sebagai posisi **plane** (`x`, `z` dari `ballSpawnPosition`; `y` diabaikan). Field yang ada dipertahankan supaya asset lama tetap valid |
| `GameConfig.cs` | Tambah `planeGravityScale`, `holeFallMargin`, `wallBounciness`, `ballLinearDrag`. Hapus `surfaceGravity` dan `tiltSpeed` (tidak dipakai) |
| `SceneBuilderBootstrapper.cs` | Bola persistent mendapat child `Ball2D` (`Rigidbody2D` + `CircleCollider2D`). Rigidbody 3D bola default kinematic |
| `SceneBuilderLevel.cs` | `BuildMejaDapur`: pasang `TableSurface` di `MejaPivot` (tinggi diukur dari bounds `Taplak`), `TableWall` di pagar, `TableHole` menggantikan `Trigger_Lubang_*` (tanpa `FallZone`/collider 3D). Scaffold: sama, untuk placeholder |
| `SceneBuilderControllerTest.cs` + `TestBallRespawn.cs` | Migrasi ke sistem baru: dinding diberi `TableWall`, respawn lewat `ResetTo` |
| `TrapGate.cs` | Lihat fase 6 |

### File yang dihapus

`Hole.cs`, `HoleTrigger.cs` (sudah tidak dipakai, digantikan `TableHole`).

## 6. Fase Pengerjaan

Setiap fase bisa dites sendiri sebelum lanjut.

**Fase 1: Marker dan dunia 2D**
- Buat `TableSurface`, `TableWall`, `TableHole`, `Plane2DWorld`, `Plane2DTrigger`.
- Tes: tambahkan marker manual di Level_MejaDapur, Play, lalu cek di Scene view (mode 2D, root `[Plane2D]`) bahwa bentuk pagar, lubang, dan finish cocok dengan meja.

**Fase 2: BallController baru**
- State machine, gravitasi dari tilt, dorong/boost, sinkron visual, transisi Falling.
- Tes di ControllerTest (paling sederhana: satu permukaan + 4 dinding): bola menggelinding mengikuti kemiringan, menempel saat meja dikocok, jatuh saat keluar tepi.

**Fase 3: Integrasi RoundManager**
- Spawn, respawn, freeze, finish, kalah.
- Tes satu match penuh di Level_MejaDapur: 4 ronde, tukar peran, nyawa berkurang saat jatuh, finish menambah skor.

**Fase 4: Builder dan scaffold**
- Builder memasang marker otomatis; Bootstrapper membuat `Ball2D`.
- Tes: Build All → Generate Lighting → Play. New Level Scene menghasilkan level yang langsung bisa dimainkan.

**Fase 5: Tuning dan cleanup**
- Samakan rasa permainan: `planeGravityScale`, `ballPushForce`, `ballLinearDrag`, `ballMaxSpeed`, `wallBounciness`.
- Hapus field dan file yang tidak dipakai.

**Fase 6: TrapGate (setelah demo, kalau trap dipakai)**
- Saat ini `TrapGate` belum dipasang di level mana pun. Rencananya: `TrapGate` mendapat pasangan `BoxCollider2D` lewat marker `TableWall`, dan `Activate` / `ForceClose` ikut menyalakan dan mematikan collider 2D-nya.

## 7. Checklist Pengujian

- [ ] Meja dikocok maksimal dengan keyboard (on/off cepat) selama 30 detik: bola tidak pernah tembus atau melompat.
- [ ] Sama, dengan gyro Arduino.
- [ ] Bola diam di meja datar tetap diam (tidak merayap).
- [ ] Bola masuk tiap lubang → animasi jatuh → nyawa berkurang → respawn di spawn.
- [ ] Bola keluar lewat celah pagar → jatuh → nyawa berkurang.
- [ ] Bola menabrak pagar dengan kecepatan maksimal + boost: tidak tembus pagar.
- [ ] Finish terpicu sekali saja per ronde.
- [ ] Freeze saat swap screen dan match end: bola berhenti total dan lanjut dari posisi spawn.
- [ ] Play langsung dari Level_MejaDapur dan play lewat Bootstrapper berperilaku sama.
- [ ] Miauw tetap mengikuti bola, termasuk saat jatuh.
- [ ] ControllerTest tetap berfungsi.

## 8. Risiko

| Risiko | Mitigasi |
|---|---|
| Rasa permainan berubah (bola terasa lebih "licin" atau lebih "berat") | Semua parameter ada di `GameConfig`, bisa di-tuning saat Play |
| Bola jatuh ke lubang terasa terlalu cepat atau terlalu lambat | `holeFallMargin` |
| Bola tidak bisa berputar-putar di bibir lubang seperti di fisika 3D | Diterima untuk versi ini. Bisa ditambah nanti dengan gaya tarik kecil ke pusat lubang |
| Physics2D dan Physics 3D punya pengaturan terpisah (timestep sama, material berbeda) | Material 2D dibuat dari kode (`PhysicsMaterial2D`), nilai di `GameConfig` |

## 9. Keputusan yang Perlu Dikonfirmasi

1. **Permukaan meja ke depan harus datar.** Pendekatan ini hanya mendukung bidang datar. Kalau ada rencana permukaan bergelombang, tanjakan, atau tonjolan di level berikutnya, sistem perlu diperluas dengan heightmap. Itu bisa ditambahkan, tapi menambah kerumitan. Jawaban ini memengaruhi desain `TableSurface`.
2. **Tidak ada interaksi dengan bibir lubang** (bagian 8). Oke untuk versi ini?
3. **ControllerTest ikut dimigrasi** di fase 2 (dipakai sebagai tempat uji pertama). Oke?
