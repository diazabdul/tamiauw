# Manifest Musik

Format: WAV 16-bit PCM, 44.1 kHz, stereo. Semua dalam C mayor, tanpa vokal. Alat musiknya marimba (melodi), ukulele (petikan akor), pizzicato (melodi pendamping), bass lembut, dan perkusi ringan (kick lembut, wood block, shaker).

| File | BPM | Bar | Panjang (s) | Peak (dBFS) | Kerasnya (dB RMS) | Energi 1–4 kHz | Loop | Volume Unity (-14 dB) |
|---|---|---|---|---|---|---|---|---|
| `music/mus_menu_loop.wav` | 105 | 32 | 73.143 | -1.6 | -19.0 | 3.2% | ya | 0.59 |
| `music/mus_game_loop.wav` | 125 | 40 | 76.8 | -1.9 | -19.1 | 2.9% | ya | 0.6 |
| `music/mus_game_loop_intense.wav` | 125 | 40 | 76.8 | -1.45 | -18.0 | 3.0% | ya | 0.53 |

Catatan:
- **Loop:** ekor setiap not di akhir lagu dilipat ke awal file, jadi sambungannya mulus secara matematis. Panjang file tepat sama dengan jumlah bar × durasi bar. Di Unity cukup centang *Loop* pada AudioSource.
- **Menu (105 BPM):** santai. Strukturnya pembuka tenang (8 bar), melodi (8 bar), bagian tengah (8 bar, kick lembut masuk), lalu melodi kembali (8 bar). Bar terakhir akor G yang mengalir kembali ke C di awal.
- **Game (125 BPM):** lebih bertenaga dari ketukan ukulele 1/8, bass memantul, dan backbeat. Strukturnya groove (4 bar), A, B, A, bridge (masing-masing 8 bar), lalu turnaround (4 bar).
- **Game intense:** tempo, kunci, panjang, dan melodinya sama dengan `mus_game_loop`. Tambahannya kick 4/4, shaker 1/16, arpeggio marimba 1/16, oktaf bass, dan glockenspiel tipis. Kedua file memakai gain yang sama, jadi bisa di-crossfade langsung dengan memutar keduanya bersamaan dan memindahkan volume selama ±2 detik.
- **Ruang untuk SFX:** energi di 1–4 kHz hanya sekitar 3%. Hampir semua energi musik ada di bawah 1 kHz, jadi suara bola dan meja tetap terdengar jelas di atasnya.
- **AUDISI_MUSIK.wav:** berisi 12 detik akhir lalu 12 detik awal menu (untuk cek sambungan loop), hal yang sama untuk game, lalu contoh crossfade game → intense di detik ke-10.
- Pengecekan dilakukan secara angka. Saya tidak bisa mendengar hasilnya.
- Melodinya disusun otomatis dari motif berulang (seed tetap). Kalau ada bagian yang kurang enak, skripnya bisa diubah per bagian.
