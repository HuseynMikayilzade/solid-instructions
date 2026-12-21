# Part_SI8 – Sİ 8, variant 8: profillərdən qaynaq karkası

- Ölçülər: a = 550, b = 550, c = 1000, d = 1000 mm; ISO rectangular tube 120 x 80 x 8; Plain Carbon Steel.
- Son versiya: **v002**, status **COMPLETED** (SOLIDWORKS 2027 rev 35-də saxlanılıb; 2021-də açılmır – STEP və ya `macro/` istifadə edin).

| Versiya | Qeyd |
|---|---|
| v001 | 3DSketch1 (tam müəyyən) → Weldment → Structural Member1–5 → End cap1 (5 mm). 20 cisim, 281.5 kq, 1080 × 1134 × 670 mm. Dayaqların üst ucları çərçivədən çıxır: Trim/Extend API ilə alınmadı, əl ilə edilməlidir. |
| v002 | Müəllimin modelindəki kimi çıxıntısız: dayaqların ucları Trim/Extend1–4 (End trim) ilə üst boruya və ayaqlara qədər kəsilib, c üzündəki dayaqların profili 90° döndərilib. 20 cisim, 265.5 kq, 1080 × 1060 × 670 mm. |

`macro/Part_SI8_karkas_SW2021.bas` – laboratoriya (SOLIDWORKS 2021) üçün eyni karkası quran VBA makrosu; bu kompüterdə VBA kimi işlədilməyib.
