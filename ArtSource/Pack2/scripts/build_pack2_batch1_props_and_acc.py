"""
Art_Pack2 Batch 1 Accessories & Complementary Farm/Mine Street Props
for 《唐唐笨笨团团镇》.

Accessories (exact v1.4 Tuanzi socket coordinates):
  - Socket_Head   = ( 0.000,  0.000, 1.000) -> A_Hat_Cowboy (Dairy Ranch Cowboy Hat)
  - Socket_Hand_R = (-0.242, -0.004, 0.232) -> A_Prop_Cowboy_MilkBucket (Fresh Milk Bucket)
  (Stone Quarry reuses Pack1 A_Hat_Miner + A_Prop_Miner_Pickaxe!)

Complementary Farm & Mine Street Props (3 shared materials):
  1. E_Prop_FarmWaterwheel (2x2 sub-grid: miniature wooden farm waterwheel over aqua brook trough)
  2. E_Prop_RanchFence     (2x1 sub-grid: modular 2.0m rustic double-rail ranch fence + hay & milk can)
  3. E_Prop_MineCartRail   (2x2 sub-grid: iron mine rail + glowing crystal ore mine cart)
  4. E_Prop_OreCrateCart   (2x1 sub-grid: mine/warehouse crate handcart with warm glowing lantern)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_pack2_batch1_props_and_acc.py
"""
import os
import sys
import math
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

SOCKET_HEAD   = ( 0.000,  0.000, 1.000)
SOCKET_HAND_R = (-0.242, -0.004, 0.232)


# ---------------------------------------------------------------------------
# 1. COWBOY PROFESSION ACCESSORIES (B_DairyRanch)
# ---------------------------------------------------------------------------
def build_hat_cowboy():
    """Chibi Ranch Cowboy Hat with curved upturned brim, red band & golden star badge."""
    b = Pack2Builder("A_Hat_Cowboy")
    # Rounded hat crown + wide sculpted brim seated cleanly above Tuanzi eyes (z >= -0.105)
    prof = [
        (0.20, -0.082), (0.27, -0.098), (0.42, -0.102), (0.50, -0.068),
        (0.49, -0.045), (0.34, -0.062), (0.26, -0.025), (0.24, 0.085),
        (0.18, 0.165), (0.09, 0.182), (0.0, 0.168),
    ]
    b.add_lathe(prof, segs=32, scale=(1.10, 0.96, 1.0), cap_bottom=False, swatch="leather_tan")
    # Classic crimson cowboy hatband + shiny gold ranch badge on front (-Y)
    b.add_torus(0.258, 0.026, major_segs=28, minor_segs=8, loc=(0, 0, -0.032),
                scale=(1.08, 0.96, 0.92), swatch="awning_red")
    b.add_cylinder(0.056, 0.056, 0.028, segs=6, loc=(0, -0.262, -0.012), rot_deg=(82, 0, 0),
                   bevel_caps=0.008, swatch="gold_bell")
    return b.build_object(ground_to_zero=False)


def build_prop_cowboy_milk_bucket():
    """Cute gleaming silver fresh-milk bucket dangling cleanly outward from Hand_R."""
    b = Pack2Builder("A_Prop_Cowboy_MilkBucket")
    cx, cy = -0.06, -0.04
    # Arched bail handle gripped at hand origin (0,0,0)
    b.add_torus(0.072, 0.013, major_segs=16, minor_segs=6, loc=(cx, cy, -0.02),
                rot_deg=(0, 90, 0), swatch="iron_dark")
    # Tapered milk bucket body hanging cleanly below hand
    b.add_cylinder(0.082, 0.105, 0.18, segs=16, loc=(cx, cy, -0.14), bevel_caps=0.02, swatch="metal_soft")
    b.add_torus(0.104, 0.016, major_segs=16, minor_segs=6, loc=(cx, cy, -0.055), swatch="sky_pastel")
    # Creamy fresh milk surface inside top of bucket!
    b.add_cylinder(0.092, 0.092, 0.024, segs=14, loc=(cx, cy, -0.058), swatch="white_clean")
    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# 2. COMPLEMENTARY FARM & MINE STREET PROPS
# ---------------------------------------------------------------------------
def build_prop_farm_waterwheel():
    """2x2 sub-grid (<= 1.96m) miniature wooden farm waterwheel spinning over a mossy aqua trough."""
    b = Pack2Builder("E_Prop_FarmWaterwheel")
    # Stone trough & sparkling water
    b.add_rounded_box((0.92, 1.82, 0.44), loc=(0, 0, 0.22), bevel=0.07, swatch="stone_mid")
    b.add_rounded_box((0.72, 1.62, 0.12), loc=(0, 0, 0.42), bevel=0.03, swatch="water_clear")
    b.add_flower_tuft((-0.56, -0.62, 0.04), scale=0.88, flower_sw="tulip_yellow", leaf_sw="moss_green")
    # Timber A-frame axle supports on left & right of trough
    for sx in (-0.42, 0.42):
        b.add_capsule((sx, -0.42, 0.36), (sx, 0.0, 1.18), 0.065, 0.055, segs=8, swatch="wood_mid")
        b.add_capsule((sx,  0.42, 0.36), (sx, 0.0, 1.18), 0.065, 0.055, segs=8, swatch="wood_mid")
    # Wheel hub, twin wooden rims & 8 paddles!
    cz = 1.16
    b.add_cylinder(0.14, 0.14, 0.96, segs=12, loc=(0, 0, cz), rot_deg=(0, 90, 0), bevel_caps=0.025, swatch="wood_dark")
    for sx in (-0.22, 0.22):
        b.add_torus(0.74, 0.068, major_segs=20, minor_segs=6, loc=(sx, 0, cz), rot_deg=(0, 90, 0), swatch="wood_dark")
    for i in range(8):
        a = i * 45.0
        rad = math.radians(a)
        py, pz = math.cos(rad) * 0.74, cz + math.sin(rad) * 0.74
        b.add_rounded_box((0.52, 0.22, 0.06), loc=(0, py, pz), rot_deg=(a + 90, 0, 0), bevel=0.02, swatch="wood_light")
        b.add_capsule((0, 0, cz), (0, math.cos(rad) * 0.72, cz + math.sin(rad) * 0.72), 0.032, 0.032, segs=6, swatch="wood_mid")
    return b.build_object(ground_to_zero=True)


def build_prop_ranch_fence():
    """2x1 sub-grid (<= 1.96m x 0.96m) modular rustic double-rail ranch wooden fence + hay & milk can."""
    b = Pack2Builder("E_Prop_RanchFence")
    # Three chunky timber ranch posts + twin horizontal split rails
    for px in (-0.88, 0.0, 0.88):
        b.add_rounded_box((0.16, 0.16, 0.94), loc=(px, 0, 0.47), bevel=0.04, swatch="wood_mid")
        b.add_rounded_box((0.20, 0.20, 0.08), loc=(px, 0, 0.95), bevel=0.025, swatch="wood_dark")
    for rz in (0.34, 0.72):
        b.add_rounded_box((1.88, 0.09, 0.11), loc=(0, 0, rz), bevel=0.025, swatch="wood_light")
    # Plump golden hay bundle & silver milk can resting cleanly on front side (-Y, strictly >= -0.45)
    b.add_cylinder(0.20, 0.20, 0.42, segs=12, loc=(-0.44, -0.18, 0.20), rot_deg=(0, 90, 10), bevel_caps=0.04, swatch="wheat_gold")
    b.add_cylinder(0.13, 0.12, 0.34, segs=12, loc=(0.48, -0.19, 0.17), bevel_caps=0.02, swatch="metal_soft")
    b.add_cylinder(0.095, 0.11, 0.11, segs=10, loc=(0.48, -0.19, 0.38), bevel_caps=0.015, swatch="sky_pastel")
    return b.build_object(ground_to_zero=True)


def build_prop_mine_cart_rail():
    """2x2 sub-grid (<= 1.96m x 1.96m) iron mine rail segment with chibi glowing crystal ore cart."""
    b = Pack2Builder("E_Prop_MineCartRail")
    rail_len = 1.88
    for i in range(6):
        ty = -0.82 + i * 0.328
        b.add_rounded_box((0.92, 0.12, 0.06), loc=(0, ty, 0.03), bevel=0.015, swatch="wood_dark")
    for sx in (-0.30, 0.30):
        b.add_rounded_box((0.065, rail_len, 0.07), loc=(sx, 0, 0.07), bevel=0.015, swatch="metal_soft")
    # Wheels & cart body
    for sx in (-0.30, 0.30):
        for wy in (-0.28, 0.28):
            b.add_cylinder(0.15, 0.15, 0.07, segs=12, loc=(sx, wy, 0.19), rot_deg=(0, 90, 0), bevel_caps=0.015, swatch="iron_dark")
    b.add_rounded_box((0.80, 1.06, 0.58), loc=(0, 0, 0.54), bevel=0.06, swatch="iron_dark", taper_top=1.14)
    b.add_rounded_box((0.90, 1.16, 0.08), loc=(0, 0, 0.82), bevel=0.025, swatch="copper_warm")
    # Glowing crystal & stone heap!
    b.add_sphere((0.26, 0.26, 0.22), loc=(0.0, 0.0, 0.88), u_segs=10, v_segs=8, swatch="stone_light")
    b.add_cylinder(0.14, 0.03, 0.52, segs=6, loc=(-0.16, -0.16, 1.04), rot_deg=(-16, 14, 0), bevel_caps=0.02, swatch="fairy_glow", mat_index=2)
    b.add_cylinder(0.12, 0.02, 0.44, segs=6, loc=( 0.18,  0.12, 1.02), rot_deg=(12, -18, 0), bevel_caps=0.02, swatch="crystal_cyan")
    b.add_sphere(0.16, loc=(0.14, -0.22, 0.92), u_segs=8, v_segs=6, swatch="crystal_pink")
    return b.build_object(ground_to_zero=True)


def build_prop_ore_crate_cart():
    """2x1 sub-grid (<= 1.96m x 0.96m) wooden mine/warehouse handcart loaded with crates & warm lantern."""
    b = Pack2Builder("E_Prop_OreCrateCart")
    # Two spoked wooden cart wheels
    for sy in (-0.36, 0.36):
        b.add_torus(0.28, 0.055, major_segs=16, minor_segs=6, loc=(-0.10, sy, 0.32), rot_deg=(90, 0, 0), swatch="wood_dark")
        b.add_cylinder(0.09, 0.09, 0.12, segs=10, loc=(-0.10, sy, 0.32), rot_deg=(90, 0, 0), swatch="iron_dark")
    # Cart bed & twin front pull handles
    b.add_rounded_box((1.12, 0.68, 0.14), loc=(-0.14, 0, 0.42), bevel=0.03, swatch="wood_mid")
    for sy in (-0.22, 0.22):
        b.add_capsule((0.36, sy, 0.42), (0.86, sy, 0.50), 0.038, 0.034, segs=8, swatch="wood_light")
    # Resting prop leg under front
    b.add_capsule((0.32, 0, 0.40), (0.32, 0, 0.06), 0.04, 0.04, segs=6, swatch="wood_dark")
    # Cargo crates + warm glowing miner lantern atop crate!
    b.add_rounded_box((0.50, 0.48, 0.44), loc=(-0.34, -0.02, 0.70), rot_deg=(0, 0, 6), bevel=0.04, swatch="wood_light")
    b.add_rounded_box((0.42, 0.42, 0.36), loc=(0.14, 0.04, 0.66), rot_deg=(0, 0, -10), bevel=0.035, swatch="straw_hat")
    b.add_cylinder(0.11, 0.11, 0.24, segs=10, loc=(-0.34, -0.02, 1.04), bevel_caps=0.02, swatch="window_glow", mat_index=1)
    b.add_cylinder(0.15, 0.05, 0.10, segs=10, loc=(-0.34, -0.02, 1.20), swatch="iron_dark")
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 1 Accessories & Street Props ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    hat = build_hat_cowboy()
    bucket = build_prop_cowboy_milk_bucket()
    for o in (hat, bucket):
        audit_mesh_object(o)
        export_pack2_fbx(o, "Accessories")

    props_specs = [
        (build_prop_farm_waterwheel, 1.96, 1.96),
        (build_prop_ranch_fence,     1.96, 0.96),
        (build_prop_mine_cart_rail,  1.96, 1.96),
        (build_prop_ore_crate_cart,  1.96, 0.96),
    ]
    built_props = []
    for fn, mw, md in props_specs:
        o = fn()
        audit_mesh_object(o, max_width=mw, max_depth=md)
        export_pack2_fbx(o, os.path.join("Environment", "StreetProps"))
        built_props.append(o)

    save_pack2_blend("Pack2_Batch1_PropsAndAcc.blend")

    # 1) Render Cowboy Accessories Fitting Sheet on real 1.0m Tuanzi (Front, 3/4, Side)
    studio_objs, cam_obj = setup_studio(floor_radius=10.0)
    tmp_path = os.path.join(PACK2_PREVIEW_DIR, "_tmp_shot.png")
    for o in [hat, bucket] + built_props:
        o.hide_render = True

    rig, t_objs = append_tuanzi_reference((0, 0, 0), 0.0)
    sp = next((o for o in t_objs if "Sprout" in o.name), None)
    if sp is not None:
        sp.hide_render = True

    hat.hide_render = False
    bucket.hide_render = False
    hat.location = SOCKET_HEAD
    bucket.location = SOCKET_HAND_R
    bpy.context.view_layer.update()

    cell = 420
    sheet_acc = np.zeros((cell, cell * 3, 4), dtype=np.float32)
    for c_idx, pos in enumerate([(0.0, -2.65, 0.88), (-1.65, -2.35, 1.05), (-2.55, 0.0, 0.92)]):
        aim_camera(cam_obj, pos, (-0.04, 0.0, 0.62), lens=54.0)
        sheet_acc[:, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
    save_pack2_sheet_png(sheet_acc, "Preview_Batch1_Accessories_Fit.png")

    for so in studio_objs + t_objs:
        if so.name in bpy.data.objects:
            bpy.data.objects.remove(so, do_unlink=True)
    hat.hide_render = True
    bucket.hide_render = True

    # 2) Render 4 Farm/Mine Street Props Day/Night alongside 1.0m Tuanzi
    cw, ch = 440, 420
    sheet_props = np.zeros((ch * 2, cw * 4, 4), dtype=np.float32)
    for row_idx, night_mode in enumerate((False, True)):
        st_objs, cam_p = setup_studio(floor_radius=16.0, night_mode=night_mode)
        rig_p, tp_objs = append_tuanzi_reference((1.05, -0.35, 0.0), -18.0)
        for c_idx, o in enumerate(built_props):
            o.hide_render = False
            bpy.context.view_layer.update()
            aim_camera(cam_p, (2.6, -4.8, 2.2), (0.0, 0.0, 0.82), lens=48.0)
            sheet_props[row_idx * ch:(row_idx + 1) * ch, c_idx * cw:(c_idx + 1) * cw, :] = render_to_numpy(cw, ch, tmp_path)
            o.hide_render = True
        for so in st_objs + tp_objs:
            if so.name in bpy.data.objects:
                bpy.data.objects.remove(so, do_unlink=True)

    save_pack2_sheet_png(sheet_props, "Preview_Batch1_Props_DayNight.png")

    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] Batch 1 Cowboy Accessories & 4 Farm/Mine Props ({VERSION}) complete!")


if __name__ == "__main__":
    main()
