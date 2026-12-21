# Sketch-First Profile Modeling & Feature Standards

Build every part as a human SOLIDWORKS engineer does in this course: **decompose the part into figures → draw each figure's complete, fully defined 2D profile sketch → create one feature from each profile → add separate sketches only for geometry in another direction.** Authoritative examples: `sources/reference-models/` (SOLIDWORKS 2021).

---

## 1. Methodology Tiers (from `AGENTS.md` Section 1)

- **`REFERENCE` (modeling style authority):**
  - `Karandas` = `Sketch1` → `Revolve1`.
  - `Val` = `Sketch1` (steps + groove + chamfer) → `Revolve1`.
  - `Part1` = `Sketch1` → `Revolve1` → `Plane1` → `Sketch2` → `Cut-Extrude1`.
  - `Yumruq` = `Sketch1` (contour + bore + keyway loop) → `Boss-Extrude1`.
- **Tier 1 `DOCUMENTED`:**
  - Fully defined (black) sketches anchored to the Origin (`Sİ 1, 2, 3, 7`).
  - Planar-face refinements and `=` paired cutouts (`Sİ 2`).
  - Centerline + half section → `Revolved Boss` (`Sİ 4`).
  - Sketch-level symmetry with `Mirror Entities` and `Circular Sketch Pattern` (`Sİ 1, 6`).
  - Tangent planes for keyways (`Sİ 5`).
- **`Sİ 5` stock-and-cut sequence:** documented as a machining-configuration exercise. Use it only when the user explicitly asks to reproduce that exercise, never as the default.
- **Tier 2 `OBSERVED PATTERN`:**
  - Default feature names.
  - Native solids only.
  - Compact trees (2–5 items in the reference models).
- **Tier 3 `NOT SPECIFIED`:**
  - 3D `Mirror` and `Pattern` features.
  - `Hole Wizard`, `Shell`, `Rib`, `Loft`, `Sweep`.
  - Use them only where the sources do not contradict.

---

## 2. Figure Decomposition & Characteristic Profiles

For every figure decide **where its shape is fully visible in 2D** and therefore which single sketch can carry it:

| Figure type | Characteristic profile | Sketch plane | Feature |
|---|---|---|---|
| Body of revolution (shaft, pin, bushing, pencil, pulley hub) | Half longitudinal section on one side of the axis | Plane containing the axis (`Front` by default), axis through the Origin | `Revolved Boss/Base` `360°` |
| Flat contour (cam, plate, link, gear blank, washer) | Full planar contour + all through-loops | `Front`/`Top` (contour plane) | `Extruded Boss/Base` `Blind` / `Mid Plane` |
| Prismatic stepped body (bracket, block, support) | The view that shows the most steps/slopes/notches (usually Front silhouette) | `Front` (or the view plane where it is true size) | `Extruded Boss/Base` `Mid Plane` for symmetric parts |
| Keyway / flat on a cylinder | Slot or rectangle seen on the cylinder surface | Tangent reference plane (`Plane1`) | `Cut-Extrude` `Blind` |
| Cross hole, side pocket, lug, boss, rib | Its own outline on the face/plane where it is true size | Planar face (`Normal To`) or reference plane | `Cut-Extrude` / `Boss-Extrude` |

**Profile-complete rule:** if a step, groove, chamfer, cone, notch, hole, or keyway lies in the same profile plane **and** is swept in the same direction as the figure's feature, draw it in that sketch. Do not add it later as a cut or chamfer.

---

## 3. Worked Patterns

### A. Plain cylinder (e.g. Ø20 × 60)
1. `Front Plane` → `Sketch`.
2. Construction `Centerline` along the axis through the Origin (horizontal).
3. Draw half of the longitudinal section: a closed rectangle whose closing edge lies **on** the centerline (start point at the Origin). The centerline overlapping the closing edge is the reference-model practice (`Val`, `Part1`).
4. Relations: `Horizontal` / `Vertical` edges, axis edge `Collinear` with the centerline.
5. `Smart Dimension`: length `60`; diameter `Ø20` (dimension the outer edge to the centerline, placed across the centerline so it reads as a diameter). The sketch turns **black**.
6. `Revolved Boss/Base` → axis = centerline, `360°` → `Revolve1`.

Tree: `Sketch1` → `Revolve1`. **Not** a circle → `Boss-Extrude1`, and never a box with cuts.

### B. Stepped shaft with groove and chamfers (`Val` pattern)
- `Sketch1` on `Front`:
  - Draw the whole stepped half profile as one closed polyline: start on the axis at the left end face, go up the end face, along each diameter step, down each shoulder, back to the axis at the right end, and close along the axis.
  - Draw the relief groove as a small rectangular notch in the profile.
  - Draw the end chamfers as short angled lines at the profile corners.
- Dimensions (`Val`: Ø25, Ø20, Ø16 groove, 70, 35, 4, chamfer 2 × 2):
  - Each diameter as a diameter dimension across the centerline.
  - Each step length.
  - Groove width × depth.
  - Chamfer as `distance × 45°` (or two distances).
- Feature: `Revolve1` (`360°`).
- Keyways (`Part1` pattern):
  1. `Plane1` parallel to `Top` and tangent to the shaft step.
  2. `Sketch2` on `Plane1`: `Straight Slot`, located and dimensioned from a shoulder.
  3. `Cut-Extrude1` `Blind` to the keyway depth.

Tree: `Sketch1` → `Revolve1` → `Plane1` → `Sketch2` → `Cut-Extrude1`.

### C. Pencil / cone tip (`Karandas` pattern)
- One closed half profile: the body edge plus the slanted tip line meeting the axis.
- Dimensions: body length, the tip **angle** (`Karandas` uses `30°`), and the diameter (`Ø5`).
- Feature: `Revolve1`. No separate cone feature.

### D. Cam / plate with bore and keyway (`Yumruq` pattern)
- `Sketch1` on `Front` (the contour plane):
  - Outer contour: arcs plus `Tangent` lines, with arc centers dimensioned from the Origin.
  - Inner loop: the bore circle, concentric with the Origin, plus the keyway notch trimmed into it (`Trim Entities`).
- Dimensions: radii (`R1`, `R2`), center distance (`L`), bore Ø, keyway width and depth.
- Feature: `Boss-Extrude1` to the thickness. The bore and keyway appear automatically from the inner loop.

Tree: `Sketch1` → `Boss-Extrude1`.

### E. Bracket / stepped prismatic support (`Sİ 2, 3` drawings)
1. `Sketch1` on `Front`: the full front silhouette with all steps, slopes and notches visible in the front view, anchored and symmetric about a vertical `Centerline` when the part is symmetric.
2. `Boss-Extrude1`: `Mid Plane` (symmetric) or `Blind`.
3. Geometry visible in another view gets one sketch per face or direction:
   - a top-view slot,
   - paired side cutouts with `=`,
   - a lug,
   - a bore.
   Each becomes a `Cut-Extrude` or `Boss-Extrude`.

---

## 4. Anti-Patterns (forbidden by default)

| Anti-pattern | Example | Correct alternative |
|---|---|---|
| Stock + carving | `Boss-Extrude` Ø50 cylinder → three `Cut-Extrude` `Flip side to cut` to make steps → `Chamfer1` | One stepped half profile (steps + chamfers) → `Revolve1` |
| Primitive stacking | Cylinder boss + cone boss + another cylinder boss for one shaft | One half profile → `Revolve1` |
| Post-hoc in-profile cut | Cam extruded solid, then bore cut, then keyway cut | Bore + keyway as inner loop of `Sketch1` |
| Chamfer feature on revolve edge | `Revolve1` → `Chamfer1` on the shaft ends | Chamfer lines in `Sketch1` |
| Sketchless primary geometry | Temp bodies, `Combine`, `Move/Copy Body`, imported geometry, surface knit | Visible profile sketch under every feature |
| Under-defined sketch | Blue sketch, no Smart Dimensions, `Fix` relations | Relations + Smart Dimensions until black |
| Mega-sketch | Front silhouette, top slots and side lugs all in one sketch | One sketch per profile plane and direction |

**Flexibility:** deviate only for a clearly better tree (readability, standard `Hole Wizard` holes, an explicit `Sİ 5` reproduction request) and state the reason in plan item 9.

---

## 5. Sketch Quality Standards

- **Origin and planes:**
  - Anchor `Sketch1` to the Origin.
  - Revolve axes run through the Origin on `Front`.
  - Symmetric parts are centered on the symmetry plane.
  - Use standard planes and planar faces first. Add reference planes only when needed (tangent keyway planes, offset or symmetry planes).
- **Entities:**
  - Use `Line`, `Centerline` (construction), `Circle`, `Centerpoint/Tangent/3-Point Arc`, `Corner/Center Rectangle`, `Straight Slot`, `Polygon`, `Sketch Fillet`, `Sketch Chamfer`, `Trim Entities`, `Mirror Entities`, `Offset Entities`.
  - Use `Spline` only for genuinely freeform shapes.
- **Relations:**
  - `Horizontal` and `Vertical` (these protect straight walls).
  - `Coincident`, `Collinear`, `Tangent`, `Concentric`, `Equal`, `Symmetric`, `Midpoint`, `Parallel`, `Perpendicular`.
  - Never use `Fix` in place of dimensions.
- **Smart Dimensions:** dimension like a drawing:
  - Revolve profiles get diameters, not radii.
  - Overall and step lengths, hole positions measured from datums, radii, angles.
  - Fully defined (black) without over-defining.
- **Symmetry inside the sketch first:**
  - Use `Centerline` + `Mirror Entities` / `Symmetric`, `=` paired shapes, and `Mid Plane` extrusion.
  - Use 3D `Mirror` only for complete feature groups that cannot be sketched symmetrically. Never mirror only a central feature.
- **Vertical walls:** use `Vertical` relations and perpendicular extrusions. Add no unjustified slopes or bevels.

---

## 6. Mandatory 16-Item Plan & Sketch-Plan Table

Complete all 16 items (`AGENTS.md` Section 4) before execution. Item 9 is a table like this:

| Sketch | Plane / face | Profile content | Key dims & relations | Feature |
|---|---|---|---|---|
| `Sketch1` | `Front` | Half profile: Ø40×60, Ø30×40, groove 3×1, 2×45° chamfers both ends | Ø40, Ø30, 60, 40, 3, 1, 2×45°; axis `Collinear` to `Centerline` | `Revolve1` 360° |
| `Sketch2` | `Plane1` (∥ `Top`, tangent to Ø30) | `Straight Slot` 8×25 | 8, 25, 5 from shoulder; `Horizontal` | `Cut-Extrude1` Blind 4 |

Then perform the **profile-complete check**: no later cut or chamfer creates geometry that could have been drawn in an earlier profile, unless the deviation is justified.

### Typical FeatureManager Order (default names)
1. `Sketch1` → `Revolve1` or `Boss-Extrude1` (complete primary profile).
2. `Plane1` (only if needed) → `Sketch2` → `Cut-Extrude1` / `Boss-Extrude2` (out-of-profile geometry).
3. Further face sketches → features (paired cutouts, lugs, cross holes).
4. `Mirror1` / `LPattern1` / `CirPattern1` (complete 3D groups only).
5. `Fillet1` / `Chamfer1` (edges not part of any profile).
