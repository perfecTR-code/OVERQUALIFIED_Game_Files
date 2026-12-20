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

## Reference Paths & Locked Sockets

- **Blender Executable:** `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe` *(Blender 5.3 is required; Blender 4.2 cannot read these `.blend` files.)*
- **Desktop Source Archive:** `C:\Users\perfecTR\Desktop\Game Design\Animations\` (`Pistol\`, `Rifle\`, `Shotgun\`)
- **Locked `AK74` `FPSWeaponSocket` Reference (do not modify unless explicitly requested):**
  - `targetBoneName`: `hand_L.R`
  - `positionOffset`: `(0.0026, 0.0066, 0.004)`
  - `rotationOffset`: `(462.5, 35.6, 25)`
  - `scaleOffset`: `(0.055, 0.055, 0.055)`

## Export Pitfalls

- Always switch Blender context to `OBJECT` mode before `bpy.ops.object.select_all` (avoids `poll() failed` when `.blend` was saved in Pose mode).
- When extracting `Camera` curves into `Assets/Resources/AnimCameraCurves.json`, keep positive `loc.z > 0` scaled to true visual ratio (`~0.342`, capped `<= +0.025 m`) so the weapon/camera never clips into the lens when `decoupleArmatureFromAnimCamera` is enabled.
