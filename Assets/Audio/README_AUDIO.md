# Audio Forsaken Hour

Semua audio dibuat dari kode (sintesis). Tidak ada sample atau rekaman pihak lain.
Total: 146 file, sekitar 12 menit audio. Format: OGG Vorbis, 44.1 kHz.

## Cara pasang
1. Salin folder `Assets/Audio` dan `Assets/Editor` ke project Unity.
2. Importer otomatis mengatur Load Type: Music dan Ambience di-stream, SFX dimuat ke memori.
3. Daftar semua file: `AUDIO_MANIFEST.csv`. Tabel sumber dan lisensi (GDD 7.5): `AUDIO_SOURCES.csv`.

## Isi folder
| Folder | Jumlah | Isi |
|---|---|---|
| Music | 9 | menu, ambient base, tension, chase, crisis, safe room, final area, sting game over, sting menang |
| SFX/Stalker | 28 | langkah patrol dan hunt, napas, geraman, endus, seret, raungan, bingung, menjauh, jumpscare, tertangkap, suara Searcher/Seeker/Harold |
| SFX/Player | 44 | langkah (3 lantai x jalan, lari, jongkok), napas, pintu, bersembunyi |
| SFX/Items | 12 | ambil item, inventory penuh, baterai, lempar, pantul, senter, shop |
| SFX/Ability | 16 | Elektro, Arsitek, Informatika, DKV, Kimia, Mesin, ability siap |
| SFX/Ambience | 3 | gedung, lab, luar gedung (loop 40 dtk) |
| SFX/Sanity | 11 | bisikan, detak jantung, suara palsu, contamination |
| SFX/Clock | 5 | tik, tok, loop, mendekat, lonceng |
| SFX/NPC | 12 | Satpam, Penjaga Kantin, Ketua BEM (4 variasi tiap NPC) |
| SFX/UI | 6 | navigasi, konfirmasi, batal, error, pause masuk dan keluar |

## Musik berlapis (GDD 7.1)
Semua layer berkunci D minor, tempo dasar 60 BPM, dan loop mulus tanpa jeda.
Putar semua layer sekaligus dari awal, lalu atur volume per layer. Dengan begitu loop tetap sinkron.

| Tingkat | Layer yang terdengar |
|---|---|
| Aman | ambient_base (boleh diam sama sekali pada bagian tertentu) |
| Waspada | ambient_base + tension_layer |
| Dikejar | ambient_base + tension_layer + chase_layer. Bus Music turun 6 dB |
| Krisis | ambient_base + tension_layer + crisis_layer |

Fade antar layer: 1.5 sampai 3 detik. Kantin memakai `music_safe_room` sebagai ganti ambient_base. Area akhir memakai `music_final_area`.
Sting (`gameover`, `victory`) diputar sekali, tanpa loop.

## Pengaturan AudioSource
| Kelompok | Spatial Blend | Loop | Catatan |
|---|---|---|---|
| Music | 0 (2D) | Ya (kecuali sting) | Output ke bus Music |
| Ambience | 0 (2D) | Ya | Output ke bus SFX |
| Stalker, langkah, pintu, item, `mesin_decoy_emit` | 1 (3D) | Sesuai kolom `loop` | Min Distance 1, Max Distance 25 sampai 30, Rolloff Logarithmic |
| UI, napas pemain, bisikan, detak jantung, jumpscare, ability HUD | 0 (2D) | Sesuai kolom `loop` | Kolom `ruang` di manifest menunjukkan 2D atau 3D |
| Stalker hunt approach | 1 (3D) | Ya | Naikkan volume saat jarak mengecil |

Semua file 3D dibuat mono supaya spasialnya benar di headphone.

## Bus dan ducking (GDD 7.6)
Buat AudioMixer dengan bus Master, Music, SFX. Default: SFX 0 dB, Music sekitar -3 dB (70 persen).
Saat Stalker masuk Hunt atau ada SFX penting, turunkan bus Music 6 dB dalam 0.3 dtk, lalu naikkan lagi dalam 1.5 dtk.
Untuk Pause: pasang filter low-pass di bus SFX dan Music (cutoff sekitar 800 Hz), lalu putar `pause_in`.

## Kebisingan pemain (GDD 7.3)
Jongkok (puncak -17 dB) lebih pelan dari jalan (-8 dB), dan jalan lebih pelan dari lari (-5 dB).
Nilai ini sama dengan urutan kebisingan yang dibaca Stalker.

## Suara palsu (Sanity)
File `sanity_fake_*` sengaja sedikit berbeda dari yang asli: terlalu kering (tanpa ruang), jarak ketukan terlalu rata, nada sedikit lebih rendah.
Pemain yang memperhatikan bisa membedakannya (GDD 7.3).

## Catatan loop
Semua file `loop = ya` di manifest memiliki jumlah sampel yang tepat dan tersambung mulus.
Bila terdengar klik di sambungan, ubah Compression Format file itu ke PCM.

## Membuat ulang
Skrip pembuat ada di `generator/` (Python, NumPy, SciPy). Setiap suara memakai seed tetap, jadi hasilnya sama setiap kali dibuat.
Ubah angka di skrip lalu jalankan ulang untuk mengubah suaranya.
