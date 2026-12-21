---
name: solidworks-photo-to-cad
description: >-
  Reconstructs mechanical parts from photographs, drawings, or multi-view images into parametric, human-like SOLIDWORKS 2021+ models using sketch-first profile modeling (complete fully defined profile sketch → Revolve/Extrude). Use when the user uploads part photos or drawings, asks to reverse-engineer or model a part in SOLIDWORKS, or needs a SOLIDWORKS VBA macro or manual modeling workflow.
---

# SOLIDWORKS Photo-to-CAD Workflow (Claude Code)

> **Reference module resolution:** read `./references/<module>` when this skill was installed globally/standalone; inside a workspace read `.agents/skills/solidworks-photo-to-cad/references/<module>`. Core rules: `AGENTS.md` (loaded via `CLAUDE.md`). Read only the modules needed for the current step.

Turn part photographs or drawings into an editable, parametric SOLIDWORKS 2021+ solid model (`Part_XX_vNNN.SLDPRT` + `Part_XX_vNNN.STEP`) built the way a human engineer does: **decompose into figures → draw each figure's complete, fully defined profile sketch → one feature per profile → extra sketches only for out-of-profile geometry.** Follow `AGENTS.md`; the style authority is `sources/reference-models/` (`Karandas`, `Val`, `Part1`, `Yumruq`).

## Step-by-Step Execution

1. **Analyze Views, Figures, Symmetry & Dimensions (`./references/photo-analysis-and-dimensions.md`)**
   - Prioritize explicit dimensions and orthographic views over perspective estimation; never silently alter source geometry.
   - Decompose the part into figures and name each figure's **characteristic profile** (revolve half-section, extrude contour with inner loops, or out-of-profile face sketch).
   - Run the multi-level symmetry analysis and protect straight vertical walls.
   - Build a classified dimension map (`CONFIRMED`, `CALCULATED`, `ESTIMATED`, `ASSUMED`, `UNKNOWN`).

2. **Complete the 16-Item Plan with the Sketch-Plan Table (`./references/sketch-and-feature-standards.md`)**
   - Item 9 lists every sketch: plane/face, profile content, key Smart Dimensions & relations, consuming feature.
   - Profile-complete check: steps, grooves, chamfers, cones (revolve) and through-holes, bores, keyway notches (extrude) are in the profile sketch—not added later as cuts/chamfers.
   - Forbidden by default: stock + carving (`Flip side to cut` steps), primitive stacking, sketchless geometry, under-defined sketches, mega-sketches. Deviate only with a stated reason.

3. **Execute by Priority**
   - **Priority 1 — SOLIDWORKS Desktop / Live COM (`./references/desktop-workflow.md`):** when desktop GUI or live COM (`SldWorks.Application` + C# `csc.exe` / Interop DLLs) is available. Detect the version (`RevisionNumber`), build sketches with `SketchManager` so they appear in the tree, apply `Plain Carbon Steel` + `Shaded With Edges` when no material is specified.
   - **Priority 2 — Complete VBA Macro (`./references/vba-api-fallback.md`, `./references/vba-template.bas`):** complete, version-aware `Option Explicit` module reproducing the sketch plan one-to-one, with relations, Smart Dimensions, error handling, rebuild, `.SLDPRT` + `.STEP` export.
   - **Priority 3 — Manual Guide:** shortest sketch-first SOLIDWORKS steps (draw profile → relations/dimensions until black → feature).

4. **Verify & Recover (`./references/verification-and-recovery.md`)**
   - Rebuild with zero feature errors, body count, bounding box, mass/volume, physical symmetry (a `Mirror` feature is not proof), vertical walls, multi-view alignment.
   - **Sketch-first tree audit:** every feature owns a fully defined sketch; no carving or in-profile cuts/chamfers; tree matches the sketch plan.
   - Fix root causes in sketches/features; never fall back to carving, primitive stacking, or surfaces.

5. **Save Versioned Outputs & Report**
   - Never overwrite or delete earlier versions; save `Part_XX_vNNN.SLDPRT` + `.STEP` in `outputs/Part_XX/vNNN/`, update `outputs/Part_XX/README.md`, state the SOLIDWORKS version used (files saved in a newer release do not open in an older one), and report per `AGENTS.md` Sections 6–7.
