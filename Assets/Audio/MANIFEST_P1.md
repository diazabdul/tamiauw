# Manifest Audio Prioritas 1

Semua file WAV 16-bit PCM, 44.1 kHz, mono. Peak one-shot dinormalisasi ke -1.5 dBFS dan roll loop ke -3 dBFS, jadi semuanya dalam rentang -3..-1 dBFS sesuai brief.
Karena semua peak dibuat setinggi itu, level relatif antar kategori (brief §3.2) diatur lewat kolom **Volume Unity** (AudioSource.volume). Nilai itu dihitung dari kerasnya file (RMS maksimum per 100 ms) supaya jingle = 0 dB, gameplay = -3, meja/respawn = -6, UI = -9, loop = -12.

Pengecekan dilakukan secara angka (peak, panjang, awal suara, sambungan loop). Saya tidak bisa mendengar hasilnya, jadi tolong dengarkan dulu lewat AUDISI_P1.wav.

| File | Panjang (s) | SR | Peak (dBFS) | Kerasnya (dB RMS) | Loop | Varian | Target relatif | Volume Unity |
|---|---|---|---|---|---|---|---|---|
| `ball/sfx_ball_roll_loop.wav` | 3.0 | 44100 | -3.0 | -14.9 | ya | 1 | -12 dB | 0.46 |
| `ball/sfx_ball_wall_01.wav` | 0.18 | 44100 | -1.5 | -14.6 | tidak | 3 | -3 dB | 1.00 |
| `ball/sfx_ball_wall_02.wav` | 0.177 | 44100 | -1.5 | -15.0 | tidak | 3 | -3 dB | 1.00 |
| `ball/sfx_ball_wall_03.wav` | 0.18 | 44100 | -1.5 | -14.7 | tidak | 3 | -3 dB | 1.00 |
| `ball/sfx_ball_bumper_01.wav` | 0.32 | 44100 | -1.5 | -10.3 | tidak | 3 | -3 dB | 0.77 |
| `ball/sfx_ball_bumper_02.wav` | 0.32 | 44100 | -1.5 | -11.3 | tidak | 3 | -3 dB | 0.86 |
| `ball/sfx_ball_bumper_03.wav` | 0.32 | 44100 | -1.5 | -11.1 | tidak | 3 | -3 dB | 0.84 |
| `ball/sfx_ball_boost.wav` | 0.6 | 44100 | -1.5 | -12.2 | tidak | 1 | -3 dB | 0.96 |
| `ball/sfx_ball_fall.wav` | 1.049 | 44100 | -1.5 | -9.5 | tidak | 1 | -3 dB | 0.70 |
| `ball/sfx_life_lost.wav` | 0.731 | 44100 | -1.5 | -9.2 | tidak | 1 | -6 dB | 0.48 |
| `ball/sfx_ball_finish.wav` | 1.19 | 44100 | -1.5 | -11.1 | tidak | 1 | 0 dB | 1.00 |
| `table/sfx_table_trap.wav` | 0.5 | 44100 | -1.5 | -14.4 | tidak | 1 | -6 dB | 0.87 |
| `table/sfx_table_warning.wav` | 0.26 | 44100 | -1.5 | -10.6 | tidak | 1 | -6 dB | 0.56 |
| `table/sfx_table_punish_lock.wav` | 0.619 | 44100 | -1.5 | -9.7 | tidak | 1 | -3 dB | 0.72 |
| `table/sfx_table_punish_reverse.wav` | 0.8 | 44100 | -1.5 | -9.8 | tidak | 1 | -3 dB | 0.73 |
| `round/sfx_round_win.wav` | 1.52 | 44100 | -1.5 | -11.5 | tidak | 1 | 0 dB | 1.00 |
| `round/sfx_round_lose.wav` | 1.341 | 44100 | -1.5 | -6.1 | tidak | 1 | 0 dB | 0.67 |
| `ui/sfx_ui_move_01.wav` | 0.08 | 44100 | -1.5 | -13.3 | tidak | 3 | -9 dB | 0.55 |
| `ui/sfx_ui_move_02.wav` | 0.08 | 44100 | -1.5 | -13.4 | tidak | 3 | -9 dB | 0.55 |
| `ui/sfx_ui_move_03.wav` | 0.08 | 44100 | -1.5 | -13.1 | tidak | 3 | -9 dB | 0.53 |
| `ui/sfx_ui_confirm.wav` | 0.2 | 44100 | -1.5 | -10.1 | tidak | 1 | -9 dB | 0.38 |
| `ui/sfx_ui_back.wav` | 0.18 | 44100 | -1.5 | -10.5 | tidak | 1 | -9 dB | 0.40 |

Catatan:
- `sfx_ball_roll_loop` panjangnya tepat 3.000 s dan tidak punya transien berulang, aman di-pitch 0.7–1.6×.
- Wall, bumper, dan ui_move punya 3 varian. Varian ini juga aman di-pitch ±10% di Unity.
- Finish, round_win, dan round_lose bernada C mayor, jadi jangan di-pitch acak.
- File lama di `Assets\KonterDapur\Audio\ktr_sfx_*` sudah digantikan: klik → `sfx_ui_confirm`, hukuman → `sfx_table_punish_lock`/`_reverse`. File BGM chiptune tetap disimpan sebagai cadangan.
- Skrip pembuatnya ada di `skrip/` dan bisa dijalankan ulang untuk membuat ulang semua file.
