# Reference Models — Human Sketch-First Modeling Style

User-provided SOLIDWORKS **2021** part files (authored on the course lab PC). They are the authoritative example of *how a human engineer builds parts* in this course and override any other modeling-style guidance (`AGENTS.md` Section 1, `REFERENCE` tier).

Feature trees below were extracted from the files themselves (feature names stored in the SLDPRT); preview PNGs are the thumbnails embedded in each file.

| File | FeatureManager tree | What the primary sketch contains | Lesson |
|---|---|---|---|
| `Karandas.SLDPRT` (pencil) | `Sketch1` → `Revolve1` | Half longitudinal profile + `Centerline`: cylinder body **and** conical tip in one closed contour | A body of revolution is one half-profile + one `Revolve`, not a cylinder plus a cone. |
| `Val.SLDPRT` (stepped shaft) | `Sketch1` → `Revolve1` | Half profile with all diameter steps, the relief groove (undercut) **and** the end chamfer | Steps, grooves and chamfers that lie in the revolve profile are drawn in the sketch, not added as `Cut` / `Chamfer` features. |
| `Part1.SLDPRT` (shaft with keyway) | `Sketch1` → `Revolve1` → `Plane1` → `Sketch2` → `Cut-Extrude1` | `Sketch1`: stepped half profile. `Sketch2` (on tangent `Plane1`): straight slot | Only geometry that does **not** lie in the revolve profile (a keyway on the cylinder surface) gets its own plane + sketch + cut. |
| `Yumruq.SLDPRT` (cam) | `Sketch1` → `Boss-Extrude1` | Outer cam contour (arcs + tangent lines) **plus** the bore circle with keyway notch as an inner loop | Through-features parallel to the extrude direction are inner loops of the same sketch; one `Boss-Extrude` creates the finished part. |

Common pattern: **decompose → draw the complete characteristic profile of each figure → one feature per profile → separate sketch only for geometry in another direction.**

## Verified sketch details (read via SOLIDWORKS 2027 COM, read-only)

All sketches are **fully defined** (`swFullyConstrained`).

| Sketch | Entities | Smart Dimensions | Notes |
|---|---|---|---|
| `Karandas` `Sketch1` (Front) | Vertical construction centerline (0,0)→(0,25) + 4 lines: tip line at 30°, body side, top end, closing line on the axis | Ø5 (diameter across the axis), 25 length, 30° tip angle | Axis vertical; tip defined by an **angle**, not a second length |
| `Val` `Sketch1` (Front) | Horizontal construction centerline (0,0)→(70,0) + 9-line closed half profile | Ø25, Ø20, Ø16 (groove), 70 overall, 35 shoulder, 4 groove width, 2 × 2 end chamfer | Groove and chamfer are **profile lines**; centerline overlaps the closing line on the axis |
| `Part1` `Sketch1` (Front) | Construction centerline + 7-line profile | Ø25, Ø30, 60 overall, 30 step, 2 × 2 chamfer | Same overlap of centerline and closing line |
| `Part1` `Sketch2` (`Plane1`) | `Straight Slot`: 2 R4 arcs + 2 lines + construction centerlines, `Midpoint` relations | R4 (width 8), 10 center distance; located from the shaft end | Feeds `Cut-Extrude1` (keyway) |
| `Yumruq` `Sketch1` (Front) | Arcs Ø38 base circle and Ø22 nose (centers 15 apart), two R60 flanks `Tangent` to both, bore Ø15 with 4 mm keyway notch (16 = from the opposite bore edge to the notch bottom, i.e. Ø15 + 8.5 offset), `Symmetric` about the horizontal centerline | Ø38, Ø22, Ø15, R60 ×2, 15, 4, 16 | Extruded `Blind` 20 mm; arcs are dimensioned as **diameters** where they are full-circle features |

Style rules this confirms:
- The axis centerline lies on the profile's closing edge.
- Diameters (`Ø`) are used for every turned or circular size.
- Chamfers and grooves are drawn as profile lines.
- Tangent arcs carry `Tangent` relations.
- Symmetry is expressed with a centerline and `Symmetric` relations inside the sketch.


Previews: `Karandas.png`, `Val.png`, `Part1.png`, `Yumruq.png`.
