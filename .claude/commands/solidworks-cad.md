---
description: Model a part in SOLIDWORKS 2021+ with sketch-first profile modeling per AGENTS.md
argument-hint: <part / task, e.g. "Sİ 2 Variant 7" or photo path>
---
Reconstruct the requested mechanical part (`$ARGUMENTS`) into a parametric SOLIDWORKS 2021+ solid model following `AGENTS.md` and `.agents/skills/solidworks-photo-to-cad/SKILL.md`.

1. Use the methodology hierarchy (`sources/reference-models/` style → `CAD-CAE-CAM-Serbest-Ish-2026.docx` `Sİ 1–10` → supplemental rules).
2. Complete the 16-item pre-modeling plan before creating geometry, including figure decomposition and the **sketch-plan table** (one complete, fully defined profile sketch per feature; revolve bodies = `Centerline` + half profile → `Revolve`; flat/prismatic = full contour + inner loops → `Extrude`; extra sketches only for out-of-profile geometry). No stock + carving.
3. Execute via Priority 1 (live SOLIDWORKS COM/C#, version detected via `RevisionNumber`, `Plain Carbon Steel` + `Shaded With Edges`) or Priority 2 (complete version-aware VBA macro).
4. Verify `ForceRebuild3` + feature errors, `1` solid body, bounding box, symmetry, volume, the sketch-first tree audit, and multi-view alignment; save `outputs/Part_XX/vNNN/Part_XX_vNNN.SLDPRT` + `.STEP` (state the SOLIDWORKS version) and report in the 6-section format.
