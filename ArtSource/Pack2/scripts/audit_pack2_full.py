"""
Automated Full Compliance Audit for 《唐唐笨笨团团镇》 Art_Pack2.

Imports/inspects EVERY asset across ArtSource/Pack2/*.blend and verifies 1-to-1 FBX parity
against UnityExport/Pack2/:
  - Expected 12 mid-tier buildings x 16 variants (Lv1-Lv4 x A-D) = 192 building FBXs
  - Expected 12 new profession accessory FBXs
  - Expected 13 complementary street prop & lamp FBXs
  - Total = 217 FBXs + canonical T_Pack1_Palette.png
  - Zero unauthorized/unshared materials (strictly subset of M_Pack1_Palette, M_Pack1_WindowGlow, M_Pack1_FairyGlow)
  - Strict centered footprint bounds (3x3 <= 5.96x5.96m, 4x3 <= 7.96x5.96m, 4x4 <= 7.96x7.96m)
  - Grounded pivot (min_z >= -0.02m) for all buildings and street props

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python ArtSource/Pack2/scripts/audit_pack2_full.py
"""
import os
import sys
import json
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack2_common import (  # noqa: E402
    PACK2_DIR,
    UNITY_PACK2_DIR,
    clear_scene,
)

ALLOWED_MATS = {"M_Pack1_Palette", "M_Pack1_WindowGlow", "M_Pack1_FairyGlow"}

BUILDING_SPECS = {
    "B_TuanziWarehouse":   ("Pack2_B_TuanziWarehouse.blend",   (3, 3)),
    "B_ResearchInstitute": ("Pack2_B_ResearchInstitute.blend", (4, 3)),
    "B_StoneQuarry":       ("Pack2_B_StoneQuarry.blend",       (3, 3)),
    "B_StrawberryOrchard": ("Pack2_B_StrawberryOrchard.blend", (4, 4)),
    "B_DairyRanch":        ("Pack2_B_DairyRanch.blend",        (4, 4)),
    "B_MaterialWorkshop":  ("Pack2_B_MaterialWorkshop.blend",  (4, 3)),
    "B_MilkTeaShop":       ("Pack2_B_MilkTeaShop.blend",       (4, 3)),
    "B_CraftWorkshop":     ("Pack2_B_CraftWorkshop.blend",     (4, 3)),
    "B_ConvenienceStore":  ("Pack2_B_ConvenienceStore.blend",  (3, 3)),
    "B_CornerCafe":        ("Pack2_B_CornerCafe.blend",        (3, 3)),
    "B_CreamApartment":    ("Pack2_B_CreamApartment.blend",    (4, 3)),
    "B_WarmCanteen":       ("Pack2_B_WarmCanteen.blend",       (4, 4)),
}

PROP_ACC_BLENDS = [
    "Pack2_Pilot_PropsAndAcc.blend",
    "Pack2_Batch1_PropsAndAcc.blend",
    "Pack2_Batch2_PropsAndAcc.blend",
    "Pack2_Batch3_Props.blend",
]

EXPECTED_ACCESSORIES = {
    "A_Hat_Scholar", "A_Prop_Scholar_Flask", "A_Prop_Scholar_Blueprint",
    "A_Hat_Clerk", "A_Prop_Clerk_Tray", "A_Prop_Clerk_Abacus",
    "A_Hat_Cowboy", "A_Prop_Cowboy_MilkBucket",
    "A_Hat_Artisan", "A_Prop_Artisan_Palette",
    "A_Hat_Patissier", "A_Prop_Patissier_MilkTea",
}

EXPECTED_ENV_SPECS = {
    # StreetProps
    "E_Prop_CafeUmbrellaSet":    ("Environment/StreetProps", 1.96, 1.96),
    "E_Prop_DessertSignboard":   ("Environment/StreetProps", 0.96, 0.96),
    "E_Prop_FarmWaterwheel":     ("Environment/StreetProps", 1.96, 1.96),
    "E_Prop_RanchFence":         ("Environment/StreetProps", 1.96, 0.96),
    "E_Prop_MineCartRail":       ("Environment/StreetProps", 1.96, 1.96),
    "E_Prop_OreCrateCart":       ("Environment/StreetProps", 1.96, 0.96),
    "E_Prop_MilkTeaStandee":     ("Environment/StreetProps", 0.96, 0.96),
    "E_Prop_BazaarStall":        ("Environment/StreetProps", 1.96, 1.96),
    "E_Prop_CanteenPicnicTable": ("Environment/StreetProps", 1.96, 1.96),
    "E_Prop_ApartmentBoard":     ("Environment/StreetProps", 0.96, 0.96),
    # Lamps
    "E_Lamp_CommercialString":   ("Environment/Lamps",       2.76, 0.96),
    "E_Lamp_BoutiquePost":       ("Environment/Lamps",       0.98, 0.96),
    "E_Lamp_CanteenLanternPost": ("Environment/Lamps",       0.96, 0.96),
}


def inspect_mesh(obj):
    mats = {m.name for m in obj.data.materials if m is not None}
    bad_mats = sorted(mats - ALLOWED_MATS)
    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    zs = [v.co.z for v in obj.data.vertices]
    return {
        "mats": sorted(mats),
        "bad_mats": bad_mats,
        "min_x": min(xs), "max_x": max(xs),
        "min_y": min(ys), "max_y": max(ys),
        "min_z": min(zs), "max_z": max(zs),
        "dx": max(xs) - min(xs),
        "dy": max(ys) - min(ys),
        "dz": max(zs) - min(zs),
        "tris": sum(len(p.vertices) - 2 for p in obj.data.polygons),
    }


def main():
    errors = []
    report = {
        "buildings": {},
        "accessories": {},
        "environment": {},
        "summary": {},
    }

    # 1. Check canonical palette texture
    pal_path = os.path.join(UNITY_PACK2_DIR, "Textures", "T_Pack1_Palette.png")
    if not os.path.exists(pal_path):
        errors.append(f"Missing palette texture: {pal_path}")

    # 2. Audit all 12 buildings x 16 variants = 192 meshes & FBXs
    total_building_fbx = 0
    total_unshared_mats = 0
    all_tris = []

    for b_id, (blend_name, (cx, cy)) in BUILDING_SPECS.items():
        blend_path = os.path.join(PACK2_DIR, blend_name)
        if not os.path.exists(blend_path):
            errors.append(f"Missing blend: {blend_path}")
            continue
        clear_scene()
        with bpy.data.libraries.load(blend_path, link=False) as (df, dt):
            dt.objects = [n for n in df.objects if n.startswith(b_id + "_Lv")]
        objs = {o.name: o for o in dt.objects if o is not None}

        max_w = cx * 2.0 - 0.04
        max_d = cy * 2.0 - 0.04
        b_max_dx = b_max_dy = b_max_dz = 0.0
        b_min_tris, b_max_tris = 10**9, 0

        for lv in (1, 2, 3, 4):
            for var in ("A", "B", "C", "D"):
                name = f"{b_id}_Lv{lv}_{var}"
                fbx_path = os.path.join(UNITY_PACK2_DIR, "Buildings", f"{name}.fbx")
                if not os.path.exists(fbx_path) or os.path.getsize(fbx_path) == 0:
                    errors.append(f"Missing or empty FBX: {fbx_path}")
                else:
                    total_building_fbx += 1

                if name not in objs:
                    errors.append(f"Missing mesh {name} in {blend_name}")
                    continue

                info = inspect_mesh(objs[name])
                if info["bad_mats"]:
                    total_unshared_mats += len(info["bad_mats"])
                    errors.append(f"{name} unauthorized materials: {info['bad_mats']}")
                if info["dx"] > max_w + 0.02 or abs(info["min_x"]) > max_w * 0.5 + 0.02 or abs(info["max_x"]) > max_w * 0.5 + 0.02:
                    errors.append(f"{name} X bounds [{info['min_x']:.2f}, {info['max_x']:.2f}] exceed {cx}x{cy} ({max_w:.2f}m)")
                if info["dy"] > max_d + 0.02 or abs(info["min_y"]) > max_d * 0.5 + 0.02 or abs(info["max_y"]) > max_d * 0.5 + 0.02:
                    errors.append(f"{name} Y bounds [{info['min_y']:.2f}, {info['max_y']:.2f}] exceed {cx}x{cy} ({max_d:.2f}m)")
                if info["min_z"] < -0.02:
                    errors.append(f"{name} not grounded: min_z={info['min_z']:.3f}m")

                b_max_dx = max(b_max_dx, info["dx"])
                b_max_dy = max(b_max_dy, info["dy"])
                b_max_dz = max(b_max_dz, info["dz"])
                b_min_tris = min(b_min_tris, info["tris"])
                b_max_tris = max(b_max_tris, info["tris"])
                all_tris.append(info["tris"])

        report["buildings"][b_id] = {
            "grid": f"{cx}x{cy}",
            "variants": 16,
            "max_size_m": [round(b_max_dx, 2), round(b_max_dy, 2), round(b_max_dz, 2)],
            "tris_range": [b_min_tris, b_max_tris],
        }

    # 3. Audit all accessories & environment props across the 4 prop/acc blends
    found_meshes = {}
    for blend_name in PROP_ACC_BLENDS:
        blend_path = os.path.join(PACK2_DIR, blend_name)
        if not os.path.exists(blend_path):
            errors.append(f"Missing blend: {blend_path}")
            continue
        clear_scene()
        with bpy.data.libraries.load(blend_path, link=False) as (df, dt):
            dt.objects = [n for n in df.objects if n.startswith(("A_", "E_"))]
        for o in dt.objects:
            if o is not None and o.type == 'MESH':
                found_meshes[o.name] = inspect_mesh(o)

    for acc_name in sorted(EXPECTED_ACCESSORIES):
        fbx_path = os.path.join(UNITY_PACK2_DIR, "Accessories", f"{acc_name}.fbx")
        if not os.path.exists(fbx_path) or os.path.getsize(fbx_path) == 0:
            errors.append(f"Missing or empty FBX: {fbx_path}")
        if acc_name not in found_meshes:
            errors.append(f"Missing accessory mesh: {acc_name}")
            continue
        info = found_meshes[acc_name]
        if info["bad_mats"]:
            total_unshared_mats += len(info["bad_mats"])
            errors.append(f"{acc_name} unauthorized materials: {info['bad_mats']}")
        report["accessories"][acc_name] = {
            "size_m": [round(info["dx"], 3), round(info["dy"], 3), round(info["dz"], 3)],
            "tris": info["tris"],
        }

    for env_name, (subcat, max_w, max_d) in sorted(EXPECTED_ENV_SPECS.items()):
        fbx_path = os.path.join(UNITY_PACK2_DIR, subcat, f"{env_name}.fbx")
        if not os.path.exists(fbx_path) or os.path.getsize(fbx_path) == 0:
            errors.append(f"Missing or empty FBX: {fbx_path}")
        if env_name not in found_meshes:
            errors.append(f"Missing env mesh: {env_name}")
            continue
        info = found_meshes[env_name]
        if info["bad_mats"]:
            total_unshared_mats += len(info["bad_mats"])
            errors.append(f"{env_name} unauthorized materials: {info['bad_mats']}")
        if info["dx"] > max_w + 0.02 or info["dy"] > max_d + 0.02:
            errors.append(f"{env_name} footprint {info['dx']:.2f}x{info['dy']:.2f}m exceeds {max_w:.2f}x{max_d:.2f}m")
        if info["min_z"] < -0.02:
            errors.append(f"{env_name} not grounded: min_z={info['min_z']:.3f}m")
        report["environment"][env_name] = {
            "category": subcat,
            "size_m": [round(info["dx"], 2), round(info["dy"], 2), round(info["dz"], 2)],
            "tris": info["tris"],
        }

    # 4. Count actual FBXs on disk in UnityExport/Pack2
    disk_fbxs = []
    for root, _, files in os.walk(UNITY_PACK2_DIR):
        for f in files:
            if f.lower().endswith(".fbx"):
                disk_fbxs.append(os.path.relpath(os.path.join(root, f), UNITY_PACK2_DIR))

    expected_total = 192 + len(EXPECTED_ACCESSORIES) + len(EXPECTED_ENV_SPECS)
    if len(disk_fbxs) != expected_total:
        errors.append(f"Disk FBX count mismatch: found {len(disk_fbxs)}, expected {expected_total}")

    report["summary"] = {
        "total_buildings": len(BUILDING_SPECS),
        "total_building_fbxs": total_building_fbx,
        "total_accessories_fbxs": len(EXPECTED_ACCESSORIES),
        "total_environment_fbxs": len(EXPECTED_ENV_SPECS),
        "total_fbxs_on_disk": len(disk_fbxs),
        "unshared_material_count": total_unshared_mats,
        "allowed_shared_materials": sorted(ALLOWED_MATS),
        "errors_count": len(errors),
        "errors": errors,
    }

    out_json = os.path.join(PACK2_DIR, "Pack2_Audit_Report.json")
    with open(out_json, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2, ensure_ascii=False)

    print("=== Pack2 Full Compliance Audit ===")
    print(f"  Buildings : {len(BUILDING_SPECS)} types x 16 variants = {total_building_fbx} FBXs")
    print(f"  Accessories: {len(EXPECTED_ACCESSORIES)} FBXs")
    print(f"  Env Props : {len(EXPECTED_ENV_SPECS)} FBXs")
    print(f"  Total Disk: {len(disk_fbxs)} FBXs (Expected: {expected_total})")
    print(f"  Unshared Materials: {total_unshared_mats}")
    print(f"  Report saved: {out_json}")

    if errors:
        print("\n[AUDIT FAILED] Errors:")
        for e in errors:
            print(f"  - {e}")
        sys.exit(1)
    else:
        print("\n[AUDIT PASSED] 100% compliant across all 217 Pack2 assets!")


if __name__ == "__main__":
    main()
