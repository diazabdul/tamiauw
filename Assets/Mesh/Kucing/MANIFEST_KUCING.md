# Manifest: model kucing (1 mesh, 4 material)

| File | Isi |
|---|---|
| `kcg_kucing.fbx` | Mesh `Kucing` (2 material: tubuh + garis luar), 3 mesh mata (`Mata_Normal`, `Mata_Senang`, `Mata_Panik`), rig `Kucing_Rig` (Root, Badan, Kepala, Kaki_Kiri, Kaki_Kanan, Ekor_1, Ekor_2) |
| `kcg_tex_jahe/kopi/susu/awan.png` | Tekstur 512 x 512, UV sama. Ganti `_MainTex` di material per kucing |
| `kucing_contact_sheet.png` | Pratinjau Blender (4 kucing, 4 pose) |
| `skrip/` | `build_kucing.py` (bangun + ekspor), `render_kucing.py` (pratinjau), `kucing.blend` |

- Tinggi duduk sekitar 1,0 unit; kucing menghadap +Z di Unity. Di game dipakai skala sekitar 4,5. Sekitar 8.900 segitiga (termasuk garis luar).
- Animasi (30 fps): Idle (61 f, loop), Tekan (31, loop), Angkat (31, loop), Guncang (20), Senang (30), Panik (31).
- Garis luar = mesh cangkang terbalik (material ke-2, Cull Back, warna #2B1E3F, unlit). Dibuat otomatis oleh Tools > Maze Rivals > Tambah Kucing Meja ke Scene Terbuka.
- Mata: nyalakan satu dari tiga objek mata, matikan dua lainnya.
- Aksen warna mengikuti README UI: Jahe oranye belang, Kopi hitam arang mata hijau, Susu krem bercak abu mata biru, Awan biru-abu mata kuning.
