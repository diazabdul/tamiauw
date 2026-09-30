# Brief Proyek: Maze Rivals (Prototipe Keyboard)

## 1. Konteks

Ini proyek tugas kuliah: game Unity 3D **kompetitif asimetris** untuk 2 pemain di satu komputer.
Nantinya game dikendalikan controller fisik berbasis Arduino Nano (MPU6050 untuk Meja, joystick
analog KY-023 untuk Bola, plus push button). Komponen belum datang, jadi **tahap sekarang adalah
membuat gameplay yang sudah bisa dimainkan penuh dengan keyboard**, dengan arsitektur yang
memudahkan penggantian input ke Arduino (Serial) nanti tanpa mengubah logika gameplay.

## 2. Konsep game

- **Peran Meja**: memiringkan arena/labirin untuk menjatuhkan bola ke lubang, memicu trap,
  atau menahan bola sampai waktu habis.
- **Peran Bola**: bertahan dan mencapai finish. Bola bergerak terutama karena kemiringan meja
  (gravitasi), tetapi punya **dorongan kecil** sendiri dan satu skill.
- **Aturan ronde**:
  - Durasi ronde default 75 detik (bisa diatur).
  - Bola mencapai finish → Bola menang ronde.
  - Bola jatuh ke lubang/keluar arena atau waktu habis → Meja menang ronde.
  - Setelah tiap ronde, **peran ditukar**. Satu match = 4 ronde (bisa diatur), jadi tiap pemain
    jadi Meja 2x dan Bola 2x.
  - Skor dicatat per pemain (Pemain A dan Pemain B), bukan per peran. Tie-breaker: total waktu
    finish tercepat saat menjadi Bola.

## 3. Kontrol keyboard

Input **terikat ke peran**, bukan ke pemain. Ini disengaja agar sama dengan versi hardware,
di mana controller Meja (MPU6050) dan controller Bola (joystick) adalah alat berbeda dan pemain
bertukar controller/tempat duduk saat peran ditukar.

| Peran | Gerak | Skill |
|---|---|---|
| Meja | W/S = miring depan/belakang, A/D = miring kiri/kanan | Q = aktifkan trap |
| Bola | Panah ↑↓←→ = dorongan kecil | Right Shift = boost |

Tombol tambahan: `Space` untuk mulai/lanjut ronde, `R` untuk restart match, `Esc` untuk pause.

UI harus selalu jelas menunjukkan siapa yang sedang menjadi Meja dan siapa Bola, dan di antara
ronde tampilkan layar "Tukar tempat! Pemain A sekarang jadi Bola" sebelum ronde berikutnya.

## 4. Arsitektur input (paling penting)

Script gameplay **tidak boleh** membaca keyboard secara langsung. Buat lapisan abstraksi:

```csharp
public interface ITableInput {
    Vector2 Tilt { get; }        // -1..1 per sumbu, sudah dihaluskan
    bool SkillPressedThisFrame { get; }
}

public interface IBallInput {
    Vector2 Move { get; }        // -1..1 per sumbu
    bool SkillPressedThisFrame { get; }
}
```

- Implementasi sekarang: `KeyboardTableInput` dan `KeyboardBallInput`.
- Nanti akan ditambah `ArduinoTableInput` dan `ArduinoBallInput` yang membaca Serial.
  **Jangan implementasikan Serial sekarang**, cukup pastikan arsitekturnya siap
  (misalnya komponen `InputProvider` yang memilih implementasi lewat Inspector/enum).
- Keyboard bersifat digital, sensor bersifat analog. Di `KeyboardTableInput`, nilai Tilt harus
  bergerak **perlahan** menuju target (-1/0/1) dengan kecepatan yang bisa diatur, dan kembali ke 0
  saat tombol dilepas, supaya rasanya mendekati MPU6050.

## 5. Ketentuan teknis

- **Cek dulu** versi Unity di `ProjectSettings/ProjectVersion.txt` dan apakah proyek memakai
  Input System package baru atau Input Manager lama (`ProjectSettings/ProjectSettings.asset`,
  `Packages/manifest.json`). Gunakan yang aktif secara konsisten. Jika proyek belum ada/kosong,
  laporkan ke saya sebelum lanjut.
- Pipeline render: pakai apa pun yang sudah ada di proyek, jangan diganti.
- **Fisika meja**: arena adalah Rigidbody **kinematic** yang diputar dengan `MoveRotation`
  di `FixedUpdate` (bukan mengubah `transform.rotation` langsung), supaya bola bereaksi benar.
  Sudut miring maksimum default 12°.
- **Fisika bola**: Rigidbody dengan Collision Detection `Continuous Dynamic` dan Interpolation
  aktif agar tidak tembus dinding. Dorongan bola dari pemain harus **lebih lemah** dari efek
  kemiringan maksimum, supaya peran Meja tetap dominan. Beri batas kecepatan maksimum.
- **Semua angka balancing** (sudut max, kecepatan tilt, gaya dorong bola, kekuatan boost,
  cooldown, durasi ronde, jumlah ronde) disimpan di satu `ScriptableObject` bernama
  `GameConfig`, bukan di-hardcode.
- Kode dalam bahasa Inggris, komentar singkat boleh bahasa Indonesia.
- Jangan tambahkan asset/paket pihak ketiga. Gunakan primitive Unity (Cube, Sphere, Plane)
  dengan material warna sederhana.
- Jangan buat atau ubah file `.meta` secara manual.

## 6. Skill (MVP: satu skill per peran)

- **Meja – Trap (Q)**: membuka satu atau beberapa trap gate (lantai yang menghilang/terbuka
  menjadi lubang) selama 2 detik. Cooldown 8 detik.
- **Bola – Boost (Right Shift)**: dorongan kuat sesaat ke arah input Move (atau arah kecepatan
  saat ini jika tidak ada input). Cooldown 5 detik.
- Tampilkan status cooldown kedua skill di UI.

## 7. Arena MVP (satu level)

Cukup satu level yang bisa dimainkan dari awal sampai akhir:
- Lantai labirin dengan dinding pembatas, titik start, dan zona finish (trigger, warna mencolok).
- 3–4 lubang statis (trigger "FallZone" di bawah arena mendeteksi bola jatuh).
- 2 trap gate yang dikendalikan skill Meja.
- 1 zona licin (PhysicMaterial friction rendah) sebagai variasi.
- Jalur harus bisa diselesaikan dalam ±30–45 detik oleh Bola yang bermain baik tanpa gangguan.
- Kamera tetap (tidak ikut miring) dengan sudut atas-serong yang memperlihatkan seluruh arena.

## 8. Setup scene otomatis

Saya tidak ingin menyusun scene dengan tangan. Buat **Editor script** dengan menu
`Tools > Maze Rivals > Build Prototype Scene` yang secara otomatis membuat/menimpa scene
`Assets/Scenes/MazeRivals_Prototype.unity` berisi arena, bola, kamera, cahaya, UI, dan semua
komponen yang sudah terhubung, serta membuat asset `GameConfig` default jika belum ada.
Setelah itu saya cukup klik menu tersebut lalu tekan Play.

## 9. Struktur folder

```
Assets/MazeRivals/
  Scripts/Input/      (interface + implementasi keyboard)
  Scripts/Gameplay/   (TableController, BallController, Skills, Trap, zona)
  Scripts/Game/       (RoundManager, ScoreManager, GameConfig)
  Scripts/UI/
  Editor/             (scene builder)
  Materials/
  Config/             (asset GameConfig)
Assets/Scenes/
```

## 10. Fase kerja

Kerjakan **per fase**. Di akhir setiap fase: ringkas apa yang dibuat, beri daftar langkah yang
harus saya lakukan di Unity untuk mengetes, lalu **berhenti dan tunggu konfirmasi saya**.
Kamu tidak bisa menjalankan Unity, jadi jangan klaim sesuatu "sudah berfungsi" tanpa saya tes.

1. **Fondasi**: cek proyek, buat struktur folder, `GameConfig`, interface input + implementasi
   keyboard, `TableController`, `BallController`, dan scene builder versi awal
   (arena kosong berdinding + bola). *Selesai jika:* meja bisa dimiringkan dengan WASD secara
   halus dan bola menggelinding mengikuti kemiringan serta bisa didorong dengan panah.
2. **Arena & kondisi menang**: lubang, FallZone, finish, start, zona licin, respawn bola.
   *Selesai jika:* bola jatuh atau mencapai finish terdeteksi dengan benar.
3. **Sistem ronde & skor**: timer, pergantian peran, layar tukar tempat, skor per pemain,
   layar akhir match, restart. *Selesai jika:* satu match 4 ronde bisa dimainkan sampai selesai.
4. **Skill & UI**: trap gate, boost, indikator cooldown, HUD lengkap.
   *Selesai jika:* kedua skill berfungsi dan terlihat jelas di UI.
5. **Polish & dokumentasi**: rapikan nilai default balancing, efek sederhana (warna/partikel dasar
   saat jatuh/finish), dan buat `Assets/MazeRivals/README.md` berisi cara main, daftar kontrol,
   penjelasan tiap nilai di `GameConfig`, dan catatan cara menambahkan input Arduino nanti.

## 11. Di luar cakupan tahap ini

Komunikasi Serial/Arduino, multiplayer online, menu utama yang kompleks, level tambahan,
audio kompleks, dan meja fisik bergerak (servo/motor).
