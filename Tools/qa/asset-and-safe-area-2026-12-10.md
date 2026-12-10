# Visual assets & HUD safe area — 10 Desember 2026

- Dua model Blender dengan tekstur bake 1024: Masjid Aceh (4704 tris, batas Unity 1.18 x 0.95 x 0.94 m), Rumah Bolon (4368 tris, 1.18 x 0.96 x 0.92 m). Model menggunakan material bersama dan tidak memakai rig. Import smoke test Unity: prefab, texture, material remap, bounds lulus. Model lama tetap fallback.
- Script Blender dapat menerima NTD_OUT untuk memisahkan output tiap agen. Perintah: blender -b --factory-startup --python Tools/blender/batch.py -- prop_masjid_kubah_1 prop_rumah_bolon_1.
- UI safe area: layout HUD/panel menggunakan Screen.safeArea, origin IMGUI kiri-atas; koordinat hit dan world overlay memakai transform sama. Skenario matematika 16:9, 20:9 dengan notch asimetris, inset atas/bawah dan 4:3 lulus di Unity. Tidak menggantikan uji HP.
- Tidak mengubah database balancing, aturan combat, atau progres pemain.
