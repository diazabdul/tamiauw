# Manifest Audio Prioritas 2

Formatnya sama dengan prioritas 1: WAV 16-bit PCM, 44.1 kHz, mono. Peak one-shot -1.5 dBFS dan peak loop -3 dBFS. Kolom **Volume Unity** memakai acuan yang sama dengan MANIFEST_P1, jadi kedua tabel bisa langsung dipakai bersamaan.

Semua file dicek secara angka. Saya tidak bisa mendengar hasilnya, jadi tolong cek lewat AUDISI_P2.wav. Di file audisi itu setiap loop diputar 2× berturut-turut supaya sambungannya ikut terdengar.

| File | Panjang (s) | SR | Peak (dBFS) | Kerasnya (dB RMS) | Loop | Varian | Target relatif | Volume Unity |
|---|---|---|---|---|---|---|---|---|
| `zone/sfx_zone_boostpad.wav` | 0.4 | 44100 | -1.5 | -12.4 | tidak | 1 | -6 dB | 0.69 |
| `zone/sfx_zone_sticky.wav` | 0.45 | 44100 | -1.5 | -13.0 | tidak | 1 | -6 dB | 0.74 |
| `zone/sfx_zone_slippery.wav` | 0.35 | 44100 | -1.5 | -8.2 | tidak | 1 | -6 dB | 0.43 |
| `zone/sfx_zone_fan_loop.wav` | 2.0 | 44100 | -3.0 | -16.1 | ya | 1 | -12 dB | 0.53 |
| `ball/sfx_ball_respawn.wav` | 0.35 | 44100 | -1.5 | -9.0 | tidak | 1 | -6 dB | 0.47 |
| `ball/sfx_ball_roll_loop_b.wav` | 3.0 | 44100 | -3.0 | -14.6 | ya | 1 | -12 dB | 0.45 |
| `table/sfx_table_tilt_loop.wav` | 3.0 | 44100 | -3.0 | -17.3 | ya | 1 | -12 dB | 0.61 |
| `round/sfx_round_tick.wav` | 0.1 | 44100 | -1.5 | -17.5 | tidak | 1 | -6 dB | 1.00 |
| `round/sfx_round_tick_urgent.wav` | 0.12 | 44100 | -1.5 | -16.0 | tidak | 1 | -6 dB | 1.00 |
| `round/sfx_round_start.wav` | 0.741 | 44100 | -1.5 | -10.9 | tidak | 1 | 0 dB | 1.00 |
| `round/sfx_round_swap.wav` | 0.765 | 44100 | -1.5 | -12.0 | tidak | 1 | -6 dB | 0.66 |
| `match/sfx_match_win.wav` | 2.8 | 44100 | -1.5 | -11.7 | tidak | 1 | 0 dB | 1.00 |
| `match/sfx_match_draw.wav` | 1.52 | 44100 | -1.5 | -8.9 | tidak | 1 | 0 dB | 0.93 |
| `ui/sfx_ui_denied.wav` | 0.2 | 44100 | -1.5 | -9.9 | tidak | 1 | -9 dB | 0.37 |
| `ui/sfx_ui_pause_open.wav` | 0.25 | 44100 | -1.5 | -8.9 | tidak | 1 | -9 dB | 0.33 |
| `ui/sfx_ui_pause_close.wav` | 0.25 | 44100 | -1.5 | -8.9 | tidak | 1 | -9 dB | 0.33 |
| `cat/sfx_cat_lockin.wav` | 0.55 | 44100 | -1.5 | -11.3 | tidak | 1 | -9 dB | 0.43 |

Catatan:
- `sfx_ball_roll_loop_b` adalah versi kedua dari roll loop. Suaranya dengung kayu rendah (sekitar 100–250 Hz) tanpa desis. Pakai salah satu dari dua versi, mana yang lebih pas di game.
- `sfx_table_tilt_loop` dibuat dari derit kayu yang tidak teratur, jadi karakternya berbeda dari roll loop yang berupa dengung halus.
- `sfx_zone_sticky` dan `sfx_zone_slippery` aman di-pitch ±10%.
- Tick biasa dan tick urgent masih satu keluarga suara: ketukan kayu. Tick urgent lebih tinggi dan ditambah denting kecil.
- `sfx_round_start`, `sfx_match_win`, dan `sfx_match_draw` bernada C mayor, jadi jangan di-pitch acak.
