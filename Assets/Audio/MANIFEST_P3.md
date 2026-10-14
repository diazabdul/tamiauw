# Manifest Audio Prioritas 3

WAV 16-bit PCM, 44.1 kHz. Semua mono kecuali `sfx_amb_kitchen_loop` yang stereo. Peak one-shot -1.5 dBFS, peak loop -3 dBFS. Volume Unity memakai acuan yang sama dengan P1 dan P2.

Pengecekan dilakukan secara angka. Saya tidak bisa mendengar hasilnya, jadi tolong cek lewat AUDISI_P3.wav (kitchen loop diputar 2× dan digabung jadi mono).

| File | Panjang (s) | Kanal | Peak (dBFS) | Kerasnya (dB RMS) | Loop | Target relatif | Volume Unity |
|---|---|---|---|---|---|---|---|
| `cat/sfx_cat_jahe_happy.wav` | 0.599 | mono | -1.5 | -9.2 | tidak | -6 dB | 0.48 |
| `cat/sfx_cat_jahe_panic.wav` | 0.7 | mono | -1.5 | -10.6 | tidak | -6 dB | 0.56 |
| `cat/sfx_cat_kopi_happy.wav` | 0.449 | mono | -1.5 | -8.0 | tidak | -6 dB | 0.42 |
| `cat/sfx_cat_kopi_panic.wav` | 0.6 | mono | -1.5 | -9.7 | tidak | -6 dB | 0.51 |
| `cat/sfx_cat_susu_happy.wav` | 0.599 | mono | -1.5 | -6.7 | tidak | -6 dB | 0.36 |
| `cat/sfx_cat_susu_panic.wav` | 0.65 | mono | -1.5 | -8.0 | tidak | -6 dB | 0.42 |
| `cat/sfx_cat_awan_happy.wav` | 0.499 | mono | -1.5 | -7.4 | tidak | -6 dB | 0.39 |
| `cat/sfx_cat_awan_panic.wav` | 0.6 | mono | -1.5 | -8.0 | tidak | -6 dB | 0.42 |
| `amb/sfx_amb_tick_01.wav` | 0.06 | mono | -1.5 | -20.5 | tidak | -12 dB | 0.88 |
| `amb/sfx_amb_tick_02.wav` | 0.067 | mono | -1.5 | -19.9 | tidak | -12 dB | 0.83 |
| `amb/sfx_amb_tick_03.wav` | 0.054 | mono | -1.5 | -19.7 | tidak | -12 dB | 0.81 |
| `amb/sfx_amb_bubble_01.wav` | 0.15 | mono | -1.5 | -11.2 | tidak | -12 dB | 0.30 |
| `amb/sfx_amb_bubble_02.wav` | 0.12 | mono | -1.5 | -12.4 | tidak | -12 dB | 0.35 |
| `amb/sfx_amb_bubble_03.wav` | 0.18 | mono | -1.5 | -10.3 | tidak | -12 dB | 0.27 |
| `amb/sfx_amb_kitchen_loop.wav` | 6.0 | stereo | -3.0 | -17.3 | ya | -12 dB | 0.61 |
| `table/sfx_table_punish_end.wav` | 0.447 | mono | -1.5 | -10.2 | tidak | -6 dB | 0.54 |

Catatan:
- **Kucing:** suaranya disintesis dari pita suara buatan dan formant yang bergerak "m-i-a-u", jadi gayanya kartun. Perbedaan tiap kucing:
  - Jahe: paling rendah dan hangat.
  - Kopi: lincah, nadanya naik turun dua kali.
  - Susu: lembut dan lebih berdesah.
  - Awan: paling tinggi dan ceria.
- **Panic** lebih tinggi, naiknya cepat, dan bergetar (vibrato cepat), sedangkan **happy** melengkung naik dengan sedikit angkatan di akhir.
- Ambience dapur menggantikan ambience Wastafel di brief:
  - `sfx_amb_tick_01..03`: detak jam dapur.
  - `sfx_amb_bubble_01..03`: gelembung panci mendidih.
  - `sfx_amb_kitchen_loop`: dengung kulkas halus, desis rebusan, dan gelembung jarang, dibuat seamless 6 detik.
- Tick dan bubble bisa di-pitch ±10% dan diputar acak sesekali di Unity.
- `sfx_table_punish_end`: pop naik ditambah dua not marimba (E6, G6) dan hembusan lega.
