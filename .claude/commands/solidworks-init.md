---
description: Initialize and verify the SOLIDWORKS 2021+ CAD agent workspace on this PC
argument-hint: [-TargetWorkspace <path> | -Global]
---
Initialize and verify the SOLIDWORKS Human-Like CAD environment for this workspace (or a target workspace passed in `$ARGUMENTS`).

1. On Windows run `.\init.cmd` (or `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\init-solidworks-workspace.ps1`); on macOS/Linux run `bash ./init.sh` (pass `-TargetWorkspace` / `--target` or `-Global` / `--global` if requested in `$ARGUMENTS`).
2. Read `AGENTS.md`, `.agents/skills/solidworks-photo-to-cad/SKILL.md`, and `sources/reference-models/README.md` to confirm the rules, skill references, and sketch-first reference style are active.
3. Report the detected SOLIDWORKS version(s), execution mode (`Priority 1: Live SOLIDWORKS COM + C#` vs `Priority 2: VBA Macro Fallback`), template/materials status, and confirm readiness to model parts under `AGENTS.md`.
