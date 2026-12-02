# Desain Controller Arduino: Maze Rivals

Dokumen ini menjelaskan hardware controller fisik yang **sudah dirakit dan diuji per komponen**,
serta apa yang perlu dibuat agar controller itu menggantikan input keyboard di game Unity yang
sudah berjalan. Baca dokumen ini bersama `BRIEF_MAZE_RIVALS.md` dan kode yang sudah ada di proyek.

> **Status (Des 2026): dokumen ini adalah desain awal. Implementasi akhir sedikit berbeda.**
> Untuk gambaran terkini baca [`README.md`](../README.md) di root repo. Perbedaan utamanya:
>
> | Desain awal | Implementasi sekarang |
> |---|---|
> | 2 LED (hijau = Meja, merah = Bola), pin D5 dan D6 | **1 LED** di D5. `T` dan `B` sama-sama menyalakannya, `O` mematikan, `I` mengedipkan sebanyak `PLAYER_ID` |
> | Tombol tekan joystick (SW, D2) dipakai kalibrasi | D2 sekarang **push button Back** (kembali/pause). Klik joystick tidak dibaca lagi |
> | Kolom terakhir baris data bernama `sw` | Kolom itu bernama `back` (posisi dan nilai 0/1 sama). Di Unity: `ControllerData.back` |
> | Deteksi otomatis port saat mulai | **Port tetap per slot**: dua komponen `SerialController` (Ardity) di scene, satu per pemain. Controller yang salah slot hanya diberi peringatan (`PLAYER_ID` tidak cocok) |
> | Kalibrasi netral joystick lewat tombol | Netral joystick diambil **otomatis** dari 30 sampel pertama setelah terhubung |
> | Kelas `ArduinoTableInput` / `ArduinoBallInput` | Satu kelas `ArduinoPlayerInput` per pemain yang mengimplementasikan `ITableInput`, `IBallInput`, dan `IMenuInput` |
>
> Bagian 5 dan 6 di bawah adalah brief kerja awal dan dibiarkan apa adanya sebagai catatan sejarah.

## 1. Perubahan konsep dari brief awal

Brief awal mengasumsikan input **terikat ke peran** (controller Meja dan controller Bola berbeda,
pemain bertukar tempat). Desain hardware sekarang berbeda:

- Ada **2 controller identik**, masing-masing milik satu **pemain** (Player 1 dan Player 2).
- Pemain **tidak berpindah tempat** saat peran ditukar. Controller tetap di tangan pemain yang sama.
- Setiap controller selalu mengirim **semua** datanya (kemiringan, joystick, tombol). **Unity yang
  memutuskan** data mana yang dipakai berdasarkan peran pemain itu di ronde berjalan.
- LED di controller menyala sebagai pelengkap peran saat ini (desain awal: hijau = Meja, merah = Bola;
  sekarang hanya satu LED, lihat catatan status di atas). Perintah LED dikirim dari Unity.

Konsekuensinya: input harus dipetakan **per pemain**, dan `RoundManager` yang menghubungkan
peran ke pemain di tiap ronde. Interface `ITableInput` dan `IBallInput` yang sudah ada tetap dipakai
sebagai kontrak ke gameplay, hanya implementasinya yang bertambah.

## 2. Hardware (per controller, keduanya identik)

Komponen: Arduino Nano V3 (ATmega328P, clone CH340), MPU6050 GY-521, joystick analog KY-023,
2 push button (Skill dan Back), 1 LED, 1 resistor 220Ω.

| Fungsi | Pin Nano | Catatan |
|---|---|---|
| Joystick VRx | A0 | Nilai analog 0..1023, netral ±512 |
| Joystick VRy | A1 | Nilai analog 0..1023, netral ±512 |
| Tombol Back | D2 | Push button, `INPUT_PULLUP`, ditekan = LOW (kaki lain ke GND) |
| Tombol Skill | D3 | Push button, `INPUT_PULLUP`, ditekan = LOW (kaki lain ke GND) |
| LED | D5 | Lewat resistor 220Ω, HIGH = nyala |
| MPU6050 SDA | A4 | I2C, alamat 0x68 (atau 0x69) |
| MPU6050 SCL | A5 | I2C |

Tidak ada tombol kalibrasi terpisah. Netral joystick dikalibrasi otomatis di Unity, dan klik joystick
(SW) tidak dihubungkan.

Koneksi ke komputer: kabel USB data, satu per controller, keduanya ke laptop yang sama.
Baud rate Serial **115200**.

Status pengujian: setiap komponen sudah diuji satu per satu pada controller pertama dengan sketch
tes sederhana. Firmware lengkap (bagian 4) dan controller kedua **belum dibuat**.

## 3. Protokol Serial

Teks per baris, diakhiri `\n`, 115200 baud, 8N1.

### Arduino → Unity

Sekali saat boot (setelah MPU6050 siap):

```
HELLO,<id>
```

Lalu terus-menerus sekitar 60 kali per detik (interval ±16 ms):

```
D,<id>,<pitch>,<roll>,<joyX>,<joyY>,<skill>,<back>
```

| Field | Tipe | Arti |
|---|---|---|
| id | int | 1 atau 2, ID pemain (konstanta `PLAYER_ID` di firmware) |
| pitch | float, 1 desimal | Derajat, dihitung dari accelerometer, sudah dihaluskan |
| roll | float, 1 desimal | Derajat, dihitung dari accelerometer, sudah dihaluskan |
| joyX | int 0..1023 | Nilai mentah `analogRead(A0)` |
| joyY | int 0..1023 | Nilai mentah `analogRead(A1)` |
| skill | 0 atau 1 | 1 = tombol skill sedang ditekan |
| back | 0 atau 1 | 1 = tombol Back sedang ditekan (dulu `sw`, tombol tekan joystick) |

Contoh: `D,1,-3.4,12.1,512,498,0,0`

Firmware mengirim nilai **mentah/terhaluskan**. Kalibrasi netral, deadzone, normalisasi ke -1..1,
dan deteksi edge tombol dilakukan di **Unity**.

Jika MPU6050 gagal terbaca, firmware tetap mengirim baris `D` dengan pitch dan roll `0.0`, agar
joystick dan tombol tetap berfungsi.

### Unity → Arduino

Satu karakter per perintah, tanpa newline:

| Karakter | Efek |
|---|---|
| `T` | LED nyala (peran Meja / Table) |
| `B` | LED nyala (peran Bola / Ball) |
| `O` | LED mati |
| `I` | Kedip identifikasi: LED berkedip sebanyak `id` kali, lalu kembali ke keadaan LED sebelumnya |

Dengan satu LED, `T` dan `B` tidak dibedakan. Saat boot, LED mati sampai ada perintah dari Unity.

## 4. Firmware Arduino

Lokasi: `Arduino/MazeRivalsController/MazeRivalsController.ino`

Ketentuan:

- **Satu file untuk kedua controller.** Hanya satu konstanta yang berbeda: `const int PLAYER_ID = 1;`
  (ubah ke 2 sebelum upload ke controller kedua). Beri komentar yang jelas di atasnya.
- **Tanpa library eksternal.** Baca MPU6050 lewat `Wire` langsung: bangunkan lewat register 0x6B,
  baca accelerometer dari register 0x3B (6 byte). Pastikan urutan pembacaan byte high/low aman
  (jangan gabungkan dua `Wire.read()` dalam satu ekspresi).
- Hitung `roll = atan2(ay, az)` dan `pitch = atan2(-ax, sqrt(ay*ay + az*az))`, dalam derajat.
  Haluskan dengan low-pass filter sederhana (misalnya `x = x*0.8 + baru*0.2`; faktor jadikan konstanta).
  Gyroscope tidak dipakai.
- Semua tombol memakai `INPUT_PULLUP`; kirim 1 saat LOW (ditekan). Tambahkan debounce sederhana.
- Loop non-blocking: pakai `millis()`, tanpa `delay()` panjang. Perintah dari Unity dibaca setiap
  iterasi loop. Kedipan `I` harus dijalankan secara non-blocking juga.
- Gunakan `F()` untuk string tetap agar hemat RAM.
- Bagian atas file berisi tabel pin, konstanta, dan komentar ringkas bahasa Indonesia.

## 5. Integrasi Unity

Pertama, **pelajari kode yang sudah ada** (interface input, `RoundManager`, `GameConfig`, scene builder)
dan ikuti gayanya. Jangan menulis ulang gameplay yang sudah bekerja.

### 5.1 Lapisan Serial

- Buat `SerialControllerManager` (satu instance di scene) yang menangani kedua controller.
- Gunakan `System.IO.Ports.SerialPort`. Ini biasanya butuh **Api Compatibility Level = .NET Framework**
  di Player Settings. Periksa pengaturan saat ini dan laporkan jika perlu diubah; jangan diubah diam-diam.
- **Deteksi otomatis controller, bukan nomor COM tetap.** Saat mulai, buka semua port serial yang
  tersedia pada 115200, baca sampai ketemu `HELLO,<id>` atau baris `D,<id>,...`, lalu petakan
  port itu ke pemain `<id>`. Urutan colok USB tidak boleh berpengaruh. Port yang tidak merespons
  dalam beberapa detik ditutup dan diabaikan.
- Nano **reset otomatis saat port dibuka**, jadi tunggu sekitar 2 detik sebelum mengirim perintah.
- Baca Serial di **thread terpisah** (atau coroutine dengan `BytesToRead`) supaya main thread tidak
  terblokir. Data terbaru disimpan dalam struktur thread-safe. Parse dengan `CultureInfo.InvariantCulture`
  karena format desimal memakai titik.
- Tutup port dengan benar pada `OnDestroy`/`OnApplicationQuit`, dan tangani cabut-colok saat runtime:
  tandai controller sebagai `Disconnected`, jangan crash, dan coba sambung ulang berkala.
- Sediakan API tulis: `SendRole(playerId, Role role)` yang mengirim `T`/`B`, plus `SendOff` dan `SendIdentify`.

### 5.2 Input per pemain

Implementasikan interface yang sudah ada untuk hardware:

- `ArduinoTableInput(playerId)` mengimplementasikan `ITableInput`.
- `ArduinoBallInput(playerId)` mengimplementasikan `IBallInput`.

Pemetaan:

| Peran | Sumber data | Output |
|---|---|---|
| Meja | `pitch`, `roll` dikurangi offset kalibrasi | `Tilt` -1..1 |
| Meja | tombol `skill` (edge naik) | `SkillPressedThisFrame` → trap |
| Bola | `joyX`, `joyY` dikurangi titik netral, dengan deadzone | `Move` -1..1 |
| Bola | tombol `skill` (edge naik) | `SkillPressedThisFrame` → boost |

Detail:

- **Tilt**: `roll` → sumbu kiri/kanan, `pitch` → sumbu depan/belakang. Sudut controller yang dianggap
  "miring penuh" (misalnya ±25°) dan flag **invert per sumbu** serta **swap sumbu** disimpan di
  `GameConfig`, karena arah pemasangan MPU6050 belum tentu sama dengan arah di game dan harus bisa
  disesuaikan tanpa mengubah kode. Sudut yang lebih kecil dari deadzone kecil dianggap 0.
- **Joystick**: titik netral diambil dari rata-rata beberapa puluh sampel pertama saat controller
  terdeteksi (jangan diasumsikan tepat 512). Deadzone dan flag invert juga di `GameConfig`.
- **Kalibrasi tilt**: saat tombol `sw` ditekan (edge naik) di fase persiapan ronde, ambil rata-rata
  pitch/roll selama ±0.5 detik sebagai offset "datar". Lakukan juga otomatis sekali di awal countdown
  ronde untuk pemain yang sedang berperan sebagai Meja. Tombol `sw` **diabaikan** selama ronde berjalan.
- Data `skill` yang datang saat controller sedang berperan lain tetap dibaca tetapi hanya dipakai
  oleh peran yang aktif; tidak ada efek silang.
- Jika controller pemain tidak terhubung, implementasi mengembalikan input netral (Tilt 0, Move 0,
  tanpa skill) dan UI menampilkan peringatan "Controller Player X tidak terhubung".

### 5.3 Peran dan LED

- `RoundManager` menentukan pemain mana yang jadi Meja dan mana yang jadi Bola di setiap ronde
  (peran ditukar tiap ronde, sesuai aturan yang sudah ada), lalu menyediakan input yang tepat ke
  `TableController` dan `BallController` lewat interface yang sudah ada.
- Pada **awal setiap ronde** (saat layar pergantian peran muncul), kirim `T` ke controller pemain
  Meja dan `B` ke controller pemain Bola. Saat match selesai atau game ditutup, kirim `O` ke keduanya.
- UI tetap menampilkan peran seperti sekarang; LED hanya pelengkap.
- Layar setup awal (sebelum match): tampilkan status koneksi kedua controller (terhubung/tidak,
  port), dan tombol untuk mengirim `I` supaya pemain tahu controller mana yang Player 1 dan Player 2.

### 5.4 Mode input

Tambahkan pilihan **mode input** di `GameConfig` atau Inspector: `Keyboard` (perilaku sekarang),
`Arduino`, atau `Auto`. Pada `Auto`, pakai Arduino jika kedua controller terdeteksi, jika tidak
kembali ke keyboard. Kode keyboard yang ada **dipertahankan** sebagai cadangan pengujian dan demo tanpa hardware.
Keyboard tetap terikat ke peran seperti sekarang; hanya jalur Arduino yang terikat ke pemain.

## 6. Fase kerja

Kerjakan **per fase**. Di akhir setiap fase: ringkas yang dibuat, beri daftar langkah tes untuk saya,
lalu **berhenti dan tunggu konfirmasi**. Kamu tidak bisa menjalankan Unity maupun mengakses hardware,
jadi jangan klaim sesuatu "sudah berfungsi" sebelum saya tes.

1. **Firmware**: buat `MazeRivalsController.ino` sesuai bagian 4. *Selesai jika:* saya upload ke Nano,
   Serial Monitor menampilkan `HELLO` dan baris `D,...` yang berubah saat controller digerakkan,
   dan mengetik `T`/`B`/`O` menyalakan LED yang benar.
2. **Lapisan Serial di Unity**: `SerialControllerManager`, deteksi otomatis, parsing, penanganan
   cabut-colok, plus komponen debug di scene yang menampilkan data mentah tiap controller.
   *Selesai jika:* saya melihat data kedua controller di layar debug dengan ID yang benar,
   tanpa memedulikan urutan colok USB.
3. **Input per pemain**: `ArduinoTableInput`/`ArduinoBallInput`, kalibrasi, opsi invert/swap di
   `GameConfig`, mode input. *Selesai jika:* meja bisa dimiringkan dan bola bisa didorong memakai
   controller, dan saya bisa memperbaiki arah yang terbalik lewat `GameConfig` saja.
4. **Integrasi peran, LED, dan UI**: `RoundManager` mengirim `T`/`B`/`O`, layar status controller,
   tombol identifikasi, peringatan terputus. *Selesai jika:* satu match penuh 4 ronde bisa dimainkan
   dengan dua controller tanpa pemain berpindah tempat, dan LED selalu sesuai peran.
5. **Dokumentasi**: perbarui `Assets/MazeRivals/README.md` dengan cara wiring, cara upload firmware
   (termasuk mengganti `PLAYER_ID`), protokol Serial, dan cara mengatur `GameConfig` untuk hardware.

## 7. Di luar cakupan

Motor getar dan feedback haptic, casing controller, koneksi nirkabel (Bluetooth/Wi-Fi), lebih dari
dua pemain, dan pemakaian gyroscope MPU6050.

## 8. Catatan untuk saya sebagai pengguna

- Controller kedua belum dirakit. Fase 1 dan 2 bisa diuji dengan satu controller dulu (kode harus
  tetap berjalan normal dengan hanya satu controller terhubung).
- Saya memakai Arduino IDE untuk upload firmware. Jangan menulis skrip build lain.
- Driver CH340 sudah terpasang di laptop.
