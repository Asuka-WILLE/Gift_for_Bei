"""
Art_Pack3 Grand Day/Night Showcase Renderer & Full Compliance Audit (87 FBXs)
for 《唐唐笨笨团团镇》.

Audits every FBX on disk in UnityExport/Pack3/ and every source mesh in ArtSource/Pack3/*.blend:
  - 5 buildings x 16 variants = 80 building FBXs
  - 7 accessories (3 head plants + 3 limited hats + 1 firework sparkler)
  - Total = 87 FBXs + canonical T_Pack1_Palette.png
  - Zero unauthorized/unshared materials (strictly subset of M_Pack1_Palette, M_Pack1_WindowGlow, M_Pack1_FairyGlow)
  - Strict centered footprints (4x4 <= 7.96x7.96m, 5x4 <= 9.96x7.96m, 8x8 <= 15.96x15.96m) & grounded pivots
  - Verifies B_DreamFerrisWheel Lv2/Lv3/Lv4 contain pivoted WheelRotor (+ 12 Gondola_00..11 on Lv3/Lv4)
  - Renders Preview_Pack3_GrandShowcase_DayNight.png with all 5 buildings + 1.0m Tuanzi scale references!

Run via:
  D:/blender/blender.exe --background --python-exit-code 1 --python ArtSource/Pack3/scripts/build_pack3_showcase_and_audit.py
"""
import os
import sys
import json
import numpy as np
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack3_common import (  # noqa: E402
    ALLOWED_MATS,
    PACK3_DIR,
    PACK3_PREVIEW_DIR,
    UNITY_PACK3_DIR,
    clear_scene,
    setup_studio,
    aim_camera,
    render_to_numpy,
    save_pack3_sheet_png,
    append_tuanzi_reference,
    audit_hierarchy,
)

BUILDING_SPECS = {
    "B_GardenVilla":      ("Pack3_B_GardenVilla.blend",      (4, 4), False),
    "B_FineCraftFactory": ("Pack3_B_FineCraftFactory.blend", (4, 4), False),
    "B_OnsenBathhouse":   ("Pack3_B_OnsenBathhouse.blend",   (5, 4), False),
    "B_ClawArcade":       ("Pack3_B_ClawArcade.blend",       (4, 4), False),
    "B_DreamFerrisWheel": ("Pack3_B_DreamFerrisWheel.blend", (8, 8), True),
}

EXPECTED_ACCESSORIES = [
    "A_Plant_Mushroom",
    "A_Plant_Strawberry",
    "A_Plant_Sunflower",
    "A_Hat_CraftGoggles",
    "A_Hat_OnsenTowel",
    "A_Hat_CelebrationCrown",
    "A_Prop_FireworkSparkler",
]


def inspect_fbx(fbx_path):
    """Import FBX cleanly into an empty scene to verify actual Unity-ready geometry, hierarchy, and materials."""
    clear_scene()
    bpy.ops.import_scene.fbx(filepath=fbx_path)
    roots = [o for o in bpy.context.scene.objects if o.parent is None]
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    mats = set()
    tris = 0
    for m in meshes:
        for mat in m.data.materials:
            if mat is not None:
                mats.add(mat.name.split(".")[0])
        tris += sum(len(p.vertices) - 2 for p in m.data.polygons)
    names = [o.name for o in bpy.context.scene.objects]
    return {
        "roots": [r.name for r in roots],
        "object_names": names,
        "mats": sorted(mats),
        "bad_mats": sorted(mats - ALLOWED_MATS),
        "tris": tris,
    }


def render_grand_showcase():
    """Render a wide Day & Night grand lineup of all 5 Pack3 hero buildings with 1.0m Tuanzis."""
    clear_scene()
    layout = [
        ("B_GardenVilla_Lv4_A",      (-17.5, -1.5, 0.0)),
        ("B_FineCraftFactory_Lv4_A", ( -8.8, -1.5, 0.0)),
        ("B_DreamFerrisWheel_Lv3_A", (  2.2,  4.8, 0.0)),
        ("B_OnsenBathhouse_Lv4_A",   ( 13.5, -1.5, 0.0)),
        ("B_ClawArcade_Lv4_A",       ( 22.8, -1.5, 0.0)),
    ]
    loaded_roots = []
    for stem, loc in layout:
        fbx_path = os.path.join(UNITY_PACK3_DIR, "Buildings", f"{stem}.fbx")
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=fbx_path)
        added = [o for o in bpy.context.scene.objects if o not in before]
        roots = [o for o in added if o.parent is None]
        for r in roots:
            r.location = loc
            loaded_roots.append(r)

    # Add 1.0m Tuanzi scale references in front of the plaza & sitting in the Onsen bath!
    append_tuanzi_reference((-17.5, -6.2, 0.0), 0.0)
    append_tuanzi_reference((-8.8,  -6.2, 0.0), -10.0)
    append_tuanzi_reference(( 2.2,  -4.8, 0.0), 8.0)
    # Two Tuanzis enjoying the open-air Onsen pool (offset from B_OnsenBathhouse at (13.5, -1.5, 0))!
    append_tuanzi_reference((13.5 + 1.55, -1.5 - 1.05, 0.22), 12.0)
    append_tuanzi_reference((13.5 + 3.05, -1.5 + 0.35, 0.22), -15.0)
    append_tuanzi_reference((22.8,  -6.2, 0.0), -5.0)

    tmp_path = os.path.join(PACK3_PREVIEW_DIR, "_tmp_grand.png")
    w, h = 1440, 620
    combined = np.zeros((h * 2, w, 4), dtype=np.float32)

    for row_idx, night_mode in enumerate((False, True)):
        studio_objs, cam_obj = setup_studio(floor_radius=75.0, night_mode=night_mode)
        bpy.context.view_layer.update()
        aim_camera(cam_obj, (2.5, -54.0, 21.0), (2.5, 1.2, 5.4), lens=36.0)
        combined[row_idx * h:(row_idx + 1) * h, :, :] = render_to_numpy(w, h, tmp_path)
        for so in studio_objs:
            if so.name in bpy.data.objects:
                bpy.data.objects.remove(so, do_unlink=True)

    save_pack3_sheet_png(combined, "Preview_Pack3_GrandShowcase_DayNight.png")
    if os.path.exists(tmp_path):
        os.remove(tmp_path)


def main():
    errors = []
    report = {"buildings": {}, "accessories": {}, "summary": {}}

    pal_path = os.path.join(UNITY_PACK3_DIR, "Textures", "T_Pack1_Palette.png")
    if not os.path.exists(pal_path):
        errors.append(f"Missing palette texture: {pal_path}")

    total_building_fbx = 0
    total_unshared_mats = 0

    for b_id, (blend_name, (cx, cy), is_hier) in BUILDING_SPECS.items():
        blend_path = os.path.join(PACK3_DIR, blend_name)
        if not os.path.exists(blend_path):
            errors.append(f"Missing blend: {blend_path}")
            continue
        max_w = cx * 2.0 - 0.04
        max_d = cy * 2.0 - 0.04
        b_max_dx = b_max_dy = b_max_dz = 0.0
        b_min_tris, b_max_tris = 10**9, 0

        for lv in (1, 2, 3, 4):
            for var in ("A", "B", "C", "D"):
                stem = f"{b_id}_Lv{lv}_{var}"
                fbx_path = os.path.join(UNITY_PACK3_DIR, "Buildings", f"{stem}.fbx")
                if not os.path.exists(fbx_path) or os.path.getsize(fbx_path) == 0:
                    errors.append(f"Missing or empty FBX: {fbx_path}")
                    continue
                total_building_fbx += 1

                # Inspect actual exported FBX for materials & hierarchy integrity
                info = inspect_fbx(fbx_path)
                if info["bad_mats"]:
                    total_unshared_mats += len(info["bad_mats"])
                    errors.append(f"{stem}.fbx unauthorized materials: {info['bad_mats']}")
                if is_hier and lv >= 2:
                    if not any(n.startswith("WheelRotor") for n in info["object_names"]):
                        errors.append(f"{stem}.fbx missing WheelRotor child node")
                if is_hier and lv >= 3:
                    gondolas = [n for n in info["object_names"] if n.startswith("Gondola_")]
                    if len(gondolas) != 12:
                        errors.append(f"{stem}.fbx expected 12 Gondola nodes, found {len(gondolas)}")

                b_min_tris = min(b_min_tris, info["tris"])
                b_max_tris = max(b_max_tris, info["tris"])

        # Measure exact bounds from blend for summary report
        clear_scene()
        bpy.ops.wm.open_mainfile(filepath=blend_path)
        for lv in (1, 2, 3, 4):
            for var in ("A", "B", "C", "D"):
                stem = f"{b_id}_Lv{lv}_{var}"
                obj = bpy.data.objects.get(stem)
                if obj is None:
                    errors.append(f"Missing object {stem} in {blend_name}")
                    continue
                try:
                    bounds = audit_hierarchy(obj, max_width=max_w, max_depth=max_d)
                    b_max_dx = max(b_max_dx, bounds["dx"])
                    b_max_dy = max(b_max_dy, bounds["dy"])
                    b_max_dz = max(b_max_dz, bounds["dz"])
                except AssertionError as exc:
                    errors.append(str(exc))

        report["buildings"][b_id] = {
            "grid": f"{cx}x{cy}",
            "variants": 16,
            "max_size_m": [round(b_max_dx, 2), round(b_max_dy, 2), round(b_max_dz, 2)],
            "tris_range": [b_min_tris, b_max_tris],
        }

    for acc in EXPECTED_ACCESSORIES:
        fbx_path = os.path.join(UNITY_PACK3_DIR, "Accessories", f"{acc}.fbx")
        if not os.path.exists(fbx_path) or os.path.getsize(fbx_path) == 0:
            errors.append(f"Missing or empty FBX: {fbx_path}")
            continue
        info = inspect_fbx(fbx_path)
        if info["bad_mats"]:
            total_unshared_mats += len(info["bad_mats"])
            errors.append(f"{acc}.fbx unauthorized materials: {info['bad_mats']}")
        report["accessories"][acc] = {"tris": info["tris"], "mats": info["mats"]}

    disk_fbxs = []
    for root_dir, _, files in os.walk(UNITY_PACK3_DIR):
        for f in files:
            if f.lower().endswith(".fbx"):
                disk_fbxs.append(os.path.relpath(os.path.join(root_dir, f), UNITY_PACK3_DIR))

    expected_total = 80 + len(EXPECTED_ACCESSORIES)
    if len(disk_fbxs) != expected_total:
        errors.append(f"Disk FBX count mismatch: found {len(disk_fbxs)}, expected {expected_total}")

    report["summary"] = {
        "total_buildings": len(BUILDING_SPECS),
        "total_building_fbxs": total_building_fbx,
        "total_accessories_fbxs": len(EXPECTED_ACCESSORIES),
        "total_fbxs_on_disk": len(disk_fbxs),
        "unshared_material_count": total_unshared_mats,
        "allowed_shared_materials": sorted(ALLOWED_MATS),
        "errors_count": len(errors),
        "errors": errors,
    }

    out_json = os.path.join(PACK3_DIR, "Pack3_Audit_Report.json")
    with open(out_json, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2, ensure_ascii=False)

    render_grand_showcase()

    print("=== Pack3 Full Compliance Audit ===")
    print(f"  Buildings  : {len(BUILDING_SPECS)} types x 16 = {total_building_fbx} FBXs")
    print(f"  Accessories: {len(EXPECTED_ACCESSORIES)} FBXs")
    print(f"  Total Disk : {len(disk_fbxs)} FBXs (Expected: {expected_total})")
    print(f"  Unshared Materials: {total_unshared_mats}")
    print(f"  Report saved: {out_json}")

    if errors:
        print("\n[AUDIT FAILED] Errors:")
        for e in errors:
            print(f"  - {e}")
        sys.exit(1)
    else:
        print("\n[AUDIT PASSED] 100% compliant across all 87 Pack3 assets!")


if __name__ == "__main__":
    main()
