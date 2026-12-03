import argparse
import os
import sys
import bpy


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1:]
    else:
        argv = []

    parser = argparse.ArgumentParser(description="Inspect or export a Blender weapon animation (.blend) to Unity FBX.")
    parser.add_argument("--blend", required=True, help="Input .blend file path")
    parser.add_argument("--fbx", required=False, help="Output .fbx file path (required unless --inspect-only)")
    parser.add_argument("--trim-to-action", action="store_true", help="Trim scene frame_end to active action's end frame in memory")
    parser.add_argument("--inspect-only", action="store_true", help="Inspect clip frame ranges, FPS, and loop end delta without exporting")
    args = parser.parse_args(argv)

    if not args.inspect_only and not args.fbx:
        parser.error("--fbx is required unless --inspect-only is specified.")
    return args


def main():
    args = parse_args()
    blend_path = os.path.abspath(args.blend)
    if not os.path.exists(blend_path):
        raise FileNotFoundError(f"Missing .blend file: {blend_path}")

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.open_mainfile(filepath=blend_path)

    scene = bpy.context.scene
    fps = (scene.render.fps / scene.render.fps_base) if scene.render.fps_base > 0 else float(scene.render.fps)
    arm = bpy.data.objects.get("Armature")
    act = arm.animation_data.action if (arm and arm.animation_data) else None
    act_name = act.name if act else "NONE"
    act_range = tuple(act.frame_range) if act else (0.0, 0.0)

    dur_scene = (scene.frame_end - scene.frame_start) / fps if fps > 0 else 0.0
    dur_act = (act_range[1] - act_range[0]) / fps if fps > 0 else 0.0

    diff = -1.0
    if arm and "hand_L.R" in arm.pose.bones:
        scene.frame_set(int(scene.frame_start))
        bpy.context.view_layer.update()
        p0 = arm.pose.bones["hand_L.R"].head.copy()
        scene.frame_set(int(scene.frame_end))
        bpy.context.view_layer.update()
        p1 = arm.pose.bones["hand_L.R"].head.copy()
        diff = (p1 - p0).length

    print(
        f"INSPECT: {os.path.basename(blend_path)} | scene={scene.frame_start}..{scene.frame_end} ({dur_scene:.3f}s)"
        f" | fps={fps:.1f} | action={act_name} range={act_range[0]:.0f}..{act_range[1]:.0f} ({dur_act:.3f}s)"
        f" | handR_endDiff={diff:.4f}"
    )

    if args.inspect_only:
        return

    if args.trim_to_action and act is not None:
        trimmed_end = int(round(act_range[1]))
        if trimmed_end > scene.frame_start and trimmed_end != scene.frame_end:
            scene.frame_end = trimmed_end
            print(f"TRIMMED: scene frame_end set in-memory to {trimmed_end}")

    fbx_path = os.path.abspath(args.fbx)
    os.makedirs(os.path.dirname(fbx_path), exist_ok=True)

    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=False,
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
    )
    print(f"EXPORTED: {fbx_path} ({os.path.getsize(fbx_path)} bytes)")


if __name__ == "__main__":
    main()
