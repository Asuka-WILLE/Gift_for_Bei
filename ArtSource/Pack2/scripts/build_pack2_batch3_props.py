"""
Art_Pack2 Batch 3 Complementary Residential & Canteen Street Props
for 《唐唐笨笨团团镇》.

Complementary Street Props & Lamps (3 shared materials, strict sub-grid bounds):
  1. E_Prop_CanteenPicnicTable (2x2 sub-grid <= 1.96m: wooden dining picnic table, benches, steaming pot & table lamp)
  2. E_Prop_ApartmentBoard     (1x1 sub-grid <= 0.96m: French cream mailbox & community notice kiosk with warm light)
  3. E_Lamp_CanteenLanternPost (1x1 sub-grid <= 0.96m: warm timber canteen lantern post with twin glowing lanterns)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_pack2_batch3_props.py
"""
import os
import sys
import numpy as np
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack2_common import (  # noqa: E402
    VERSION,
    PACK2_PREVIEW_DIR,
    Pack2Builder,
    clear_scene,
    sync_pack2_palette_texture,
    export_pack2_fbx,
    save_pack2_blend,
    save_pack2_sheet_png,
    audit_mesh_object,
    append_tuanzi_reference,
    setup_studio,
    aim_camera,
    render_to_numpy,
)


def build_prop_canteen_picnic_table():
    """2x2 sub-grid (<= 1.96m) outdoor warm wooden picnic table with steaming hotpot, bowls & fairy lantern."""
    b = Pack2Builder("E_Prop_CanteenPicnicTable")
    # Wooden trestle legs + tabletop
    for ox in (-0.56, 0.56):
        b.add_rounded_box((0.14, 0.72, 0.58), loc=(ox, 0, 0.29), bevel=0.03, swatch="wood_mid")
    b.add_rounded_box((1.58, 0.82, 0.11), loc=(0, 0, 0.60), bevel=0.035, swatch="wood_light")
    # Twin benches
    for side in (-1.0, 1.0):
        by = side * 0.66
        for ox in (-0.50, 0.50):
            b.add_rounded_box((0.11, 0.26, 0.35), loc=(ox, by, 0.175), bevel=0.02, swatch="wood_mid")
        b.add_rounded_box((1.44, 0.32, 0.08), loc=(0, by, 0.37), bevel=0.025, swatch="wood_light")
    # Central steaming ceramic soup pot + 4 cute bowls
    b.add_cylinder(0.18, 0.22, 0.16, segs=16, loc=(0, 0, 0.73), bevel_caps=0.025, swatch="awning_red")
    b.add_cylinder(0.17, 0.17, 0.03, segs=16, loc=(0, 0, 0.82), swatch="wheat_gold")
    b.add_sphere(0.08, loc=(0.0, 0.0, 0.96), u_segs=8, v_segs=6, swatch="white_clean")
    for ox, oy, sw in ((-0.48, -0.18, "white_clean"), (0.48, -0.18, "sakura_pink"),
                       (-0.48,  0.18, "candy_mint"),  (0.48,  0.18, "white_clean")):
        b.add_cylinder(0.08, 0.11, 0.09, segs=10, loc=(ox, oy, 0.70), swatch=sw)
    # Cozy table lantern arch rising from table ends
    for side in (-1.0, 1.0):
        b.add_capsule((side * 0.72, 0, 0.62), (side * 0.72, 0, 1.98), 0.038, 0.034, segs=8, swatch="wood_dark")
    b.add_capsule((-0.72, 0, 1.96), (0.72, 0, 1.96), 0.032, 0.032, segs=8, swatch="wood_dark")
    for ox in (-0.36, 0.0, 0.36):
        b.add_sphere(0.095, loc=(ox, 0, 1.82), u_segs=10, v_segs=8, swatch="window_glow", mat_index=1)
    return b.build_object(ground_to_zero=True)


def build_prop_apartment_board():
    """1x1 sub-grid (<= 0.96m) French cream residential mailbox & notice board kiosk with warm canopy light."""
    b = Pack2Builder("E_Prop_ApartmentBoard")
    b.add_rounded_box((0.86, 0.62, 0.14), loc=(0, 0, 0.07), bevel=0.04, swatch="stone_warm")
    for ox in (-0.34, 0.34):
        b.add_cylinder(0.055, 0.050, 1.84, segs=10, loc=(ox, 0.04, 1.02), swatch="white_clean")
    # Notice board frame + pastel pinned notes
    b.add_rounded_box((0.76, 0.14, 0.72), loc=(0, 0.04, 1.32), bevel=0.035, swatch="wood_mid")
    b.add_rounded_box((0.64, 0.10, 0.58), loc=(0, 0.01, 1.32), bevel=0.015, swatch="plaza_cream")
    for nx, nz, sw in ((-0.16, 1.42, "sakura_pink"), (0.14, 1.44, "sky_pastel"),
                       (-0.12, 1.18, "tulip_yellow"), (0.16, 1.19, "candy_mint")):
        b.add_rounded_box((0.18, 0.04, 0.16), loc=(nx, -0.05, nz), bevel=0.01, swatch=sw)
    # Lower resident letterbox tray
    b.add_rounded_box((0.64, 0.34, 0.36), loc=(0, -0.02, 0.66), bevel=0.04, swatch="sky_pastel")
    for cx in (-0.15, 0.15):
        b.add_rounded_box((0.22, 0.06, 0.16), loc=(cx, -0.19, 0.68), bevel=0.015, swatch="white_clean")
    # Cute scalloped peach awning cap + warm notice lamp
    b.add_rounded_box((0.92, 0.58, 0.20), loc=(0, 0.02, 1.96), bevel=0.06, swatch="roof_peach", taper_top=0.45)
    b.add_sphere(0.11, loc=(0, -0.18, 1.78), u_segs=10, v_segs=8, swatch="window_glow", mat_index=1)
    b.add_flower_tuft((-0.26, -0.20, 0.12), scale=0.58, flower_sw="sakura_pink", num_blooms=3)
    return b.build_object(ground_to_zero=True)


def build_lamp_canteen_lantern_post():
    """1x1 sub-grid (<= 0.96m) warm timber canteen lantern street post with twin red-capped paper lanterns."""
    b = Pack2Builder("E_Lamp_CanteenLanternPost")
    b.add_cylinder(0.32, 0.26, 0.24, segs=14, loc=(0, 0, 0.12), bevel_caps=0.04, swatch="stone_warm")
    b.add_cylinder(0.10, 0.085, 2.75, segs=12, loc=(0, 0, 1.56), swatch="wood_dark")
    # Little wooden gabled cap on top of post
    b.add_rounded_box((0.76, 0.44, 0.22), loc=(0, 0, 3.00), bevel=0.06, swatch="brick_warm", taper_top=0.32)
    # Crossbar holding twin glowing paper lanterns strictly inside +/- 0.46m!
    b.add_capsule((-0.34, 0, 2.74), (0.34, 0, 2.74), 0.042, 0.042, segs=8, swatch="wood_mid")
    for side in (-1.0, 1.0):
        lx = side * 0.30
        b.add_cylinder(0.018, 0.018, 0.18, segs=6, loc=(lx, 0, 2.62), swatch="iron_dark")
        b.add_sphere((0.145, 0.145, 0.22), loc=(lx, 0, 2.38), u_segs=14, v_segs=10, swatch="window_glow", mat_index=1)
        b.add_cylinder(0.09, 0.09, 0.05, segs=10, loc=(lx, 0, 2.58), swatch="awning_red")
        b.add_cylinder(0.09, 0.09, 0.05, segs=10, loc=(lx, 0, 2.18), swatch="awning_red")
    # Cute hanging wooden canteen menu plaque mid-pole
    b.add_rounded_box((0.46, 0.10, 0.52), loc=(0, -0.14, 1.50), bevel=0.03, swatch="wood_light")
    b.add_rounded_box((0.34, 0.06, 0.36), loc=(0, -0.18, 1.50), bevel=0.015, swatch="awning_red")
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 3 Residential & Canteen Street Props ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    props_specs = [
        (os.path.join("Environment", "StreetProps"), build_prop_canteen_picnic_table, 1.96, 1.96),
        (os.path.join("Environment", "StreetProps"), build_prop_apartment_board,      0.96, 0.96),
        (os.path.join("Environment", "Lamps"),       build_lamp_canteen_lantern_post, 0.96, 0.96),
    ]
    built_props = []
    for cat, fn, mw, md in props_specs:
        o = fn()
        info = audit_mesh_object(o, max_width=mw, max_depth=md)
        print(f"  [Audit] {info['name']}: {info['dx']:.2f} x {info['dy']:.2f} x {info['dz']:.2f}m, tris={info['tris']}")
        export_pack2_fbx(o, cat)
        built_props.append(o)

    save_pack2_blend("Pack2_Batch3_Props.blend")

    tmp_path = os.path.join(PACK2_PREVIEW_DIR, "_tmp_shot.png")
    for o in built_props:
        o.hide_render = True

    cw, ch = 460, 440
    sheet_props = np.zeros((ch * 2, cw * 3, 4), dtype=np.float32)
    for row_idx, night_mode in enumerate((False, True)):
        st_objs, cam_p = setup_studio(floor_radius=16.0, night_mode=night_mode)
        rig_p, tp_objs = append_tuanzi_reference((0.95, -0.35, 0.0), -18.0)
        for c_idx, o in enumerate(built_props):
            o.hide_render = False
            bpy.context.view_layer.update()
            dist = 6.2 if "Lamp" in o.name else 5.2
            tz = 1.55 if "Lamp" in o.name else 1.05
            aim_camera(cam_p, (dist * 0.46, -dist * 0.88, tz + 1.15), (0.0, 0.0, tz), lens=48.0)
            sheet_props[row_idx * ch:(row_idx + 1) * ch, c_idx * cw:(c_idx + 1) * cw, :] = render_to_numpy(cw, ch, tmp_path)
            o.hide_render = True
        for so in st_objs + tp_objs:
            if so.name in bpy.data.objects:
                bpy.data.objects.remove(so, do_unlink=True)

    save_pack2_sheet_png(sheet_props, "Preview_Batch3_Props_DayNight.png")

    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] Batch 3 Street Props ({VERSION}) complete!")


if __name__ == "__main__":
    main()
