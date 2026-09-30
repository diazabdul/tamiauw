# Maze Rivals (TAMIAUW)

Game Unity 3D **kompetitif asimetris** untuk 2 pemain di satu komputer.
Satu pemain mengendalikan meja (Tamy), satu lagi mengendalikan bola (Miauw).

## Cara Main

1. Buka Unity, klik **Tools > Maze Rivals > Build Prototype Scene**
2. Tekan **Play**
3. Tekan **Space** untuk memulai ronde

### Aturan

- **Tamy (Meja)**: miringkan arena untuk menjatuhkan Miauw ke lubang atau tahan sampai waktu habis.
- **Miauw (Bola)**: bertahan dan capai zona finish (hijau) sebelum waktu habis.
- Setiap ronde berdurasi **60 detik**. Miauw punya **3 nyawa** per ronde.
- Setelah tiap ronde, peran **ditukar** otomatis (kontrol tetap di tempat, pemain tidak perlu pindah).
- Satu match = **4 ronde** (masing-masing pemain jadi Tamy 2x dan Miauw 2x).
- Skor dicatat per pemain. Tie-breaker: total waktu finish tercepat saat jadi Miauw.

### Kondisi Menang Ronde

| Pemenang | Kondisi |
|----------|---------|
| Miauw    | Mencapai zona finish |
| Tamy     | Nyawa Miauw habis (jatuh 3x) ATAU waktu habis |

## Kontrol

| Pemain   | Gerak                              | Skill             |
|----------|------------------------------------|--------------------|
| Pemain A | W/A/S/D                            | Q (sesuai peran)   |
| Pemain B | Panah ↑↓←→                         | Right Shift        |

| Tombol   | Fungsi                |
|----------|-----------------------|
| Space    | Mulai / lanjut ronde  |
| R        | Restart match (di layar akhir) |

### Skill

- **Trap (Tamy)**: membuka trap gate (lantai jebakan) selama 2 detik. Cooldown 8 detik.
- **Boost (Miauw)**: dorongan kuat sesaat ke arah gerakan. Cooldown 5 detik.

## GameConfig (ScriptableObject)

Semua nilai balancing ada di `Assets/MazeRivals/Config/GameConfig.asset`:

| Field | Default | Keterangan |
|-------|---------|------------|
| `maxTiltAngle` | 12° | Sudut miring maksimum meja |
| `tiltForce` | 20 | Kekuatan gravitasi efektif saat meja miring |
| `ballPushForce` | 3 | Gaya dorong bola dari input pemain |
| `maxBallSpeed` | 8 | Kecepatan maksimum bola |
| `boostForce` | 6 | Kekuatan skill boost Miauw |
| `boostCooldown` | 5s | Cooldown skill boost |
| `trapDuration` | 2s | Durasi trap gate terbuka |
| `trapCooldown` | 8s | Cooldown skill trap Tamy |
| `roundDuration` | 60s | Durasi satu ronde |
| `roundsPerMatch` | 4 | Jumlah ronde per match |
| `ballLives` | 3 | Jumlah nyawa Miauw per ronde |
| `respawnDelay` | 1s | Delay sebelum Miauw respawn setelah jatuh |

## Arsitektur Input

```
ITableInput ──┐
              ├── KeyboardPlayerInput (implements both)
IBallInput  ──┘

InputProvider.SetRoles(bool playerAIsTable)
  → Menentukan mapping: player mana yang jadi Tamy, player mana yang jadi Miauw
```

Gameplay script (`TableController`, `BallController`) hanya berkomunikasi lewat interface `ITableInput` / `IBallInput`, tidak pernah membaca keyboard langsung.

### Menambahkan Input Arduino

1. Buat class `ArduinoPlayerInput` yang implement `ITableInput` dan `IBallInput`
2. Baca data serial dari Arduino (MPU6050 untuk tilt, joystick untuk move)
3. Tambahkan enum `Arduino` di `InputMode`
4. Di `InputProvider`, tambahkan referensi ke `ArduinoPlayerInput` dan pilih berdasarkan `mode`
5. Tidak perlu mengubah `TableController`, `BallController`, atau `RoundManager`

## Struktur Folder

```
Assets/MazeRivals/
  Scripts/Input/      → Interface + implementasi input
  Scripts/Gameplay/   → TableController, BallController, TrapGate, FinishZone, FallZone, ParticleEffects
  Scripts/Game/       → RoundManager, ScoreManager, GameConfig, GameBootstrap
  Scripts/UI/         → GameUI
  Editor/             → SceneBuilder (auto-build scene)
  Materials/          → Material warna untuk arena dan bola
  Config/             → GameConfig asset
Assets/Mesh/          → Model 3D (FBX) untuk dekorasi
Assets/Scenes/        → Scene hasil build
```

## Teknologi

- Unity 2022.3.62f1 LTS
- Built-in Render Pipeline
- Input Manager (legacy)
- UnityEngine.UI (legacy UI)
