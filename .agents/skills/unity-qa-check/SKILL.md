---
name: unity-qa-check
description: >-
  Use this skill to verify Unity C# compilation, scene integrity, .meta files,
  looping animation seams, and run an independent QA bug-hunter review after changes.
---

# Unity Local QA Gate & Independent Tester Workflow

## Automated 5-Gate Health Check

Run [qa_check.ps1](./scripts/qa_check.ps1) after editing C# scripts, scenes, or animations:

```powershell
powershell -ExecutionPolicy Bypass -File ".agents/skills/unity-qa-check/scripts/qa_check.ps1"
```

Optional flags:
- `-SkipCompile`: Skip Roslyn compile (useful for quick scene/meta/animation-only audits).
- `-StrictMeta`: Treat missing `.meta` files as hard failures (use right before `git commit` / `git push`).

### What the 5 Gates Check
1. **Roslyn Compile:** Compiles both `Assembly-CSharp` and `Assembly-CSharp-Editor` dynamically including newly added `.cs` files not yet indexed in Bee `.rsp` — safely while Unity Editor stays open.
2. **`.meta` Completeness:** Flags any asset or non-empty folder under `Assets/` missing a `.meta`.
3. **`SampleScene.unity` Sanity:** Checks for `0` missing scripts, verifies `Player1` references (`Pistol`, `Shotgun`, `Rifle`, `Weapon_Anim_System`, `VFXManager`, `SwaySystem`, `RifleAnimUI`), and reports `AK74` `FPSWeaponSocket` offsets.
4. **Loop Animation Seams:** Computes start-vs-end quaternion/position delta across looping `*_Fixed.anim` clips (`Idle`, `Sprint`, `Run`).
5. **Large File Guard:** Fails if any file under `Assets/`, `Packages/`, or `ProjectSettings/` exceeds 50 MB.

---

## Independent QA / Bug-Hunter Subagent Checklist

For large features (new weapon mechanics, AI, health/damage, inventory, save systems), invoke a separate QA subagent using a **different model** (e.g., `claude-sonnet-5-5-high` / `claude-opus-5-5-high` if implementation was Gemini, or `gemini-4-argon-high` for fast passes) to audit the diff read-only against these project failure modes:

1. **Coroutine & Input Overlap:** Can `Fire`, `Reload`, `Equip`, or `CancelAllReloads` leave orphaned coroutines, stuck `_isActionPlaying`, or playing `AudioSource`s?
2. **`Cursor.lockState` Conflicts:** Do UI panels respect all live menus (`WeaponSwaySystem.IsMenuOpen`, `WeaponVFXManager.IsMenuOpen`, `RifleAnimationTweakUI.IsMenuOpen`) and block shooting/look while open?
3. **`PlayerPrefs` & Inspector Overrides:** Does adding a new field break pre-existing saved JSON (`0f` default), or does `SampleScene.unity` overwrite the code default with an older serialized value?
4. **Invariants Preserved:** Were `FPSWeaponSocket` offsets and `[InitializeOnLoad]` startup safety respected?
5. **Compile & Scene Check:** Confirm `qa_check.ps1` exits with code `0`.
