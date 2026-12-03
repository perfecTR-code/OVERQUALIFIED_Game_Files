---
name: unity-anim-import
description: >-
  Use this skill when the user adds, revises, or asks to replace weapon animations (.blend / .fbx)
  for Pistol, Shotgun, or Rifle in this Unity project.
---

# Unity Weapon Animation Import Runbook

Standardizes importing Blender weapon animations from Desktop (`C:\Users\perfecTR\Desktop\Game Design\Animations\`) into Unity `Assets/Game/Animations/`.

## Steps

1. **Locate & Copy Source `.blend`:**
   - Find the newest `.blend` file under `C:\Users\perfecTR\Desktop\Game Design\Animations\`.
   - Copy it into the matching project folder:
     `Assets/Game/Animations/<Weapon>/Double_Hand/` (using `-LiteralPath` in PowerShell if filenames contain Turkish `İ` or parentheses).

2. **Inspect Timing & Loop Continuity (Read-Only):**
   - Run [export_blend_to_fbx.py](./scripts/export_blend_to_fbx.py) with `--inspect-only`:
     ```powershell
     & "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b -P ".agents/skills/unity-anim-import/scripts/export_blend_to_fbx.py" -- --blend "<path-to-blend>" --inspect-only
     ```
   - Check the `INSPECT:` line:
     - If `scene` extends past `action range` (dead tail frames), pass `--trim-to-action` on export.
     - If it is a looping clip (`Idle` / `Sprint` / `Run`) and `handR_endDiff > 0.005`, verify curves before shipping or add a `SeamlessBridge` duration in `WeaponAnimationBuilder.cs`.

3. **Export Clean Baked `.fbx`:**
   - Run:
     ```powershell
     & "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b -P ".agents/skills/unity-anim-import/scripts/export_blend_to_fbx.py" -- --blend "<project-blend-path>" --fbx "Assets/Game/Animations/<Target>.fbx" [--trim-to-action]
     ```

4. **Automatic Unity Rebuild & Slot Registration:**
   - **Existing tracked slot** (e.g., `Double_Hand_Pistol_Fire.fbx`, `Double_Hand_Rifle_Idle.fbx`, `Double_Hand_Shotgun_Run.fbx`): `WeaponAnimationPostprocessor.cs` automatically rebuilds only the updated `*_Fixed.anim` file (preserving GUID!) as soon as Unity Editor focuses/imports.
   - **Brand-new animation slot:** Register an `AnimationBuildTask` entry in `Assets/Editor/WeaponAnimationBuilder.cs`, bind the new `AnimationClip` in `WeaponAnimationSystem.cs`, and wire any speed sliders into `RifleAnimationTweakUI.cs` (`F8`).

5. **Verify Before Reporting:**
   - Confirm the `.fbx` embeds the intended `.blend` filename.
   - If you edited any `.cs` file, run `.agents/skills/unity-qa-check/scripts/qa_check.ps1`.
   - Check whether `Assets/Game/Animations/*_Fixed.anim` updated on disk; if Unity Editor is unfocused, clearly ask the user to click Unity Editor once (never fabricate `.anim` generation).
