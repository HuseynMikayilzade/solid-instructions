# Interactive Desktop & Live SOLIDWORKS Workflow (Priority 1)

Use this workflow ONLY when your agent environment actually has desktop GUI interaction tools or live SOLIDWORKS COM/API execution capability on the host machine.

**Strict Honesty Rule:** Never pretend to click SOLIDWORKS UI elements or claim a `.SLDPRT` was built if you do not have live desktop/COM tool access or if SOLIDWORKS is unavailable. Immediately switch to Priority 2 (`./vba-api-fallback.md`).

**Pre-Execution Gate:** Complete the **mandatory 16-item pre-modeling plan** (`AGENTS.md` Section 4) *before* creating sketches or running COM commands.

---

## 1. Human-Like Interactive Desktop Sequence

When operating SOLIDWORKS (2021+) interactively:

1. **Create Part Document:** Open SOLIDWORKS (2021+) → `New` → `Part` (set units to `MMGS` or match confirmed drawing units, per `Sİ 1, 2, 4, 5`).
2. **Select Primary Plane:** Click `Front Plane`, `Top Plane`, or `Right Plane` per the 16-item plan.
3. **Enter Sketch Mode:** Click `Sketch`.
4. **Draw the Complete Characteristic Profile (sketch-first):** Anchor `Sketch1` to the **Origin** and draw the figure's whole profile from the sketch plan (`./sketch-and-feature-standards.md`): for a body of revolution a construction `Centerline` on the axis plus the full half section (steps, grooves, chamfers, cone tips); for a flat/prismatic figure the full contour plus every through-loop (bores, keyway notches, windows). Never start from a plain circle/rectangle that will be carved later, and never mix unrelated directions into one mega-sketch.
5. **Apply Sketch Relations & Smart Dimensions:** Add `Horizontal`, `Vertical` (especially on straight walls/columns), `Collinear`, `Symmetric`, `Concentric`, `Tangent`, `Equal` (`=`), `Coincident` relations, then `Smart Dimension` like a drawing (diameters across the centerline for revolve profiles) until lines turn **black** (fully defined).
6. **Exit & Validate Sketch:** Exit Sketch; ensure no dangling/zero-length/self-intersecting contours.
7. **Create One Feature from the Profile:** `Revolved Boss/Base` (`360°`, axis = centerline) or `Extruded Boss/Base` (`Blind` / `Mid Plane`)—never surfaces, stacked primitives, or stock to be carved. Confirm `Merge result` on subsequent bosses.
8. **Confirm, Rebuild & Inspect:** Accept (`OK`), run `Ctrl+Q` / `Rebuild`, and inspect rotated views against the reference before adding dependent features.
9. **Out-of-Profile Geometry Only (`Normal To`):** For geometry in another direction (keyways via tangent `Plane1`, cross holes, flats, lugs, side pockets) sketch on planar faces or reference planes, constrain to existing edges/vertices, group identical paired same-face shapes (`=` per `Sİ 2`), and apply `Extruded Cut` (`Blind`, `Through All`) or secondary `Extruded Boss/Base` (`Merge result`). Do not cut geometry that belonged in an earlier profile. Keep vertical columns/walls straight unless the drawing proves a taper.
10. **Mirror Complete Symmetric Structures & Finish Edges:** Prefer symmetry inside sketches; when 3D `Mirror` is needed, select the **entire symmetric feature group** across the true symmetry plane, excluding genuinely asymmetric features. Add `Fillet`/`Chamfer` features last and only for edges not part of any profile, keeping default SOLIDWORKS names (`Sketch1`, `Revolve1`, `Boss-Extrude1`, `Cut-Extrude1`, `Mirror1`, etc.) for single parts.
11. **Final Verification:** Follow `./verification-and-recovery.md` (rebuild, single body count, bounding box, mass/volume, **physical left/right structural symmetry**, **straight vertical wall check**, and multi-view visual comparison). Capture temporary view screenshots only when needed and keep them outside `outputs/Part_XX/vNNN/`.
12. **Save Versioned Outputs:** Following `AGENTS.md` Section 7, inspect existing `outputs/Part_XX/` versions without overwriting prior work, save `Part_XX_vNNN.SLDPRT` and export `Part_XX_vNNN.STEP` into `outputs/Part_XX/vNNN/`, and update lightweight `outputs/Part_XX/README.md`.

---

## 2. Direct Local COM/API Automation (When Scripting Live SOLIDWORKS)

If desktop GUI clicks are unavailable or slower than COM scripting, and Windows has SOLIDWORKS 2021+ installed (`SldWorks.Application` ProgID registered):
- Complete the 16-item pre-modeling plan first (including the sketch-plan table) and follow the exact same sketch-first, profile-complete, Smart-Dimensioned, native-feature rules as `./vba-api-fallback.md`. Every solid feature must be created from a real sketch built with `SketchManager` (`InsertSketch`, `CreateLine`, `CreateCenterLine`, `CreateArc`, `CreateCircle`, …) so it appears under the feature in the FeatureManager tree; never use `IModeler` temporary bodies, `Combine`, or imported geometry.
- **Preferred Execution Engine on Windows (Zero Python `win32com` Dependency):** Compile a lightweight x64 C# builder using `.NET Framework 4.x csc.exe` (`C:\Windows\Microsoft.NET\Framework64\v4.0*\csc.exe`) referencing `SolidWorks.Interop.sldworks.dll` and `SolidWorks.Interop.swconst.dll` from `C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\api\redist\`.
- **Verified SOLIDWORKS API Rules (2021+, Language-Independent):**
  0. **Version detection:** Read `swApp.RevisionNumber()` (major `29` = 2021 … `35` = 2027; year = major + 1992), log it, and resolve templates from `swDefaultTemplatePart` → `swApp.GetDocumentTemplate(swDocPART, "", 0, 0, 0)` (tested on 2027: works when the preference is empty) → `swFileLocationsDocumentTemplates` → `%ProgramData%\SOLIDWORKS\SOLIDWORKS <year>\templates\Part.prtdot`. Reference the Interop DLLs of the installed version (`<SOLIDWORKS Folder>\api\redist\`, folder from `HKLM\SOFTWARE\SolidWorks\SOLIDWORKS <year>\Setup`). Remember that an `.SLDPRT` saved in a newer release will not open in an older one (e.g. 2027 → 2021).
  0b. **C# compile pitfalls (tested):** with `using SolidWorks.Interop.sldworks;` the name `Environment` is ambiguous—write `System.Environment`; `IModelDocExtension.AddSpecificDimension` takes its error code by `ref`, not `out`.
  0c. **Revolve diameter dimensions `Ø` (tested on 2027):** select the axis centerline + the profile line, then `model.Extension.AddSpecificDimension(x, y, 0, (int)swDimensionType_e.swDiametricLinearDimension, ref err)` → a doubled (`Diametric = true`) dimension whose value is the **diameter**; `SetSystemValue3(diameter)` drives the geometry correctly. `AddDimension2`, `AddSymmetricDimension` and setting `DisplayDimension.Diametric = true` afterwards all give a **radius** — do not use them for revolve diameters. Check `DisplayDimension.Diametric` after creation and report any fallback to `R`.
  1. **Standard Planes & Origin:** Locate `Front`, `Top`, `Right` by iterating `FirstFeature()` for `GetTypeName2() == "RefPlane"` (`1=Front`, `2=Top`, `3=Right`) rather than localized plane names; select Origin via `Extension.SelectByID2("", "EXTSKETCHPOINT", 0, 0, 0, ...)`.
  2. **Planar-Face Sketch Coordinates:** Always convert 3D model `(X, Y, Z)` coordinates to local sketch `(u, v)` via `ISketch.ModelToSketchTransform` so face-orientation flips never break sketch geometry.
  3. **Verified Constraint Strings (`SketchAddConstraints`):**
     - Collinear is spelled **`"sgCOLINEAR"`** (single `L` — `"sgCOLLINEAR"` silently fails).
     - Point-to-point horizontal/vertical alignment uses **`"sgHORIZONTALPOINTS2D"`** / **`"sgVERTICALPOINTS2D"`**.
     - Always verify `(swConstrainedStatus_e)sk.GetConstrainedStatus()` after adding relations & `AddDimension2` + `SetSystemValue3`.
  4. **Extrude / Cut Selection & Direction:** Right after `skMgr.InsertSketch(true)`, select the just-closed sketch via `((IFeature)model.FeatureByPositionReverse(0)).Select2(false, 0)` before calling `FeatureExtrusion3` or `FeatureCut4`:
     - In `FeatureExtrusion3(Sd, Flip, Dir, ...)`, **`Dir`** reverses extrude direction (`true` = opposite face normal).
     - In `FeatureCut4(Sd, Flip, Dir, ...)`, **`Flip`** is **`Flip side to cut`** (cuts outside the closed contour per `Sİ 4, 5`).
  5. **Chamfers & Tangent Reference Planes (`Sİ 5`):**
     - Chamfers on revolve-profile edges belong in the sketch (angled lines), not in a `Chamfer` feature (`Val` reference model).
     - For a genuine `Chamfer` feature on non-profile edges, try `CreateDefinition(swFmChamfer)` first; if it returns `null`, use `featMgr.InsertFeatureChamfer((int)swFeatureChamferOption_e.swFeatureChamferTangentPropagation, (int)swChamferType_e.swChamferAngleDistance, dist, angleRad, ...)` on pre-selected edges.
     - For tangent planes (`Sİ 5`), select `Top Plane` **First** (`swRefPlaneReferenceConstraint_Parallel`) and the cylindrical face **Second** (`swRefPlaneReferenceConstraint_Tangent`), then verify `IRefPlane.Transform` sign (with `Distance` offset fallback if needed).
  6. **Instructor-Matching Appearance & Display (Tier 3):** When no custom material/color is specified, apply **`Plain Carbon Steel`** (`C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\lang\english\sldmaterials\solidworks materials.sldmat`) via `part.SetMaterialPropertyName2` and set `model.ActiveView.DisplayMode = (int)swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges` before capturing multi-view verification renders and saving.
  7. **Anti-Hang, Process Hygiene & Flushed Logging:**
     - **Prevent zombie `SLDWORKS.exe` leaks:** Track whether the script attached to an existing instance or spawned a new one (`spawnedNew`). Always close the temporary document and, if `spawnedNew == true`, call `swApp.ExitApp()` inside a `finally` block (with PID fallback only for that newly spawned process—never terminate pre-existing user-opened `SLDWORKS` sessions). Before starting a new build, verify no hung builder `.exe` from an earlier failed run is still running.
     - **Never disturb the user's own session:** if `GetActiveObject` attaches to a SOLIDWORKS the user already has open, do not change `Visible`/`UserControl`, never close or modify their documents, work only in your own new document, and restore every preference you touched. Prefer running builds when no user session is open (or ask the user to save and close first).
     - **Prevent modal dialog deadlocks:** In a session you spawned, set `swApp.UserControl = false` and `swApp.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate, false)` before creating sketches/dimensions (restoring `swInputDimValOnCreate` in `finally`). Avoid ambiguous centerline diameter-flip heuristics in `AddDimension2` (dimension to solid axis lines or verify with `GetConstrainedStatus()`).
     - **Flushed milestone logging:** Emit `Console.WriteLine` + `Console.Out.Flush()` at every milestone (`Attach/Start`, `NewDocument`, each `Sketch`, each `Feature`, `Rebuild`, `SaveAs3`, `STEP`, `Verify`), so logs are never empty if a step stalls.
     - **Progress-based watchdog (never static hard-kill):** Whenever a COM build is backgrounded as a task, immediately arm an automatic wake-up check with the platform's mechanism (Claude Code: `run_in_background` + `Monitor` on the log or `ScheduleWakeup`; Antigravity: `schedule` with a `TimerCondition` bound to the task ID) so the agent wakes up without waiting for the user to ask. Do **not** impose a fixed total-runtime kill (complex parts may legitimately take longer); on wakeup, check whether log milestones or CPU activity are still advancing before deciding whether to keep waiting or intervene.
- Keep `Merge = True` for single-body parts, run `ForceRebuild3(False)`, verify solid body count (`GetBodies2`), bounding box (`GetPartBox`), `CoM` physical symmetry, analytical volume, and log the FeatureManager tree (feature name + type + owning sketch) for the sketch-first tree audit in `./verification-and-recovery.md`.
- Save both `Part_XX_vNNN.SLDPRT` and `Part_XX_vNNN.STEP` into `outputs/Part_XX/vNNN/` (never overwriting completed versions), verify SLDPRT reopen + `ForceRebuild3`, and update `outputs/Part_XX/README.md`.
- If COM instantiation fails (SOLIDWORKS not installed, modal dialog, COM registration error), stop guessing and fall back cleanly to Priority 2 (complete VBA macro).
