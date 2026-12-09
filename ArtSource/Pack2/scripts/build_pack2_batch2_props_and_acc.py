"""
Art_Pack2 Batch 2 Accessories & Complementary Commercial Street Props
for 《唐唐笨笨团团镇》.

Accessories (exact v1.4 Tuanzi socket coordinates):
  - Socket_Head   = ( 0.000,  0.000, 1.000):
      1. A_Hat_Artisan    (Lavender artist beret + palette pin — Craft Workshop)
      2. A_Hat_Patissier  (Strawberry-cream pleated dessert chef cap + pink bow — Milk Tea Shop)
  - Socket_Hand_R = (-0.242, -0.004, 0.232):
      3. A_Prop_Artisan_Palette   (Wooden painter's palette with colorful dabs & brush)
      4. A_Prop_Patissier_MilkTea (Chibi boba milk tea cup with pearls, cream lid & straw)
      5. A_Prop_Clerk_Abacus      (Wooden shopkeeper abacus with red/gold beads — Convenience Store)

Complementary Commercial Street Props (3 shared materials):
  1. E_Prop_MilkTeaStandee (1x1 sub-grid: cute 3D standing boba cup menu sign with warm base glow)
  2. E_Lamp_BoutiquePost   (1x1 sub-grid: ornate pastel commercial street lamp + twin flower baskets)
  3. E_Prop_BazaarStall    (2x2 sub-grid: colorful striped market souvenir & snack stall + glowing lantern)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_pack2_batch2_props_and_acc.py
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
    PACK2_DIR,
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
# 1. BATCH 2 PROFESSION ACCESSORIES
# ---------------------------------------------------------------------------
def build_hat_artisan():
    """Dreamy lavender tilted Artisan Beret with golden palette emblem & stem nub."""
    b = Pack2Builder("A_Hat_Artisan")
    prof = [
        (0.22, -0.088), (0.28, -0.098), (0.31, -0.064), (0.38, 0.020),
        (0.37, 0.088), (0.28, 0.148), (0.14, 0.178), (0.0, 0.185),
    ]
    b.add_lathe(prof, segs=32, loc=(-0.03, 0, -0.01), rot_deg=(4, -12, 0),
                scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="lavender_purple")
    b.add_torus(0.282, 0.020, major_segs=28, minor_segs=6, loc=(0, 0, -0.072),
                scale=(1.08, 0.98, 1.0), swatch="cream_wall")
    # Cute beret stem + colorful paint-dab brooch on front-left!
    b.add_capsule((-0.05, 0, 0.15), (-0.08, 0.02, 0.22), 0.024, 0.018, segs=8, swatch="merchant_velvet")
    b.add_cylinder(0.068, 0.068, 0.026, segs=14, loc=(-0.16, -0.255, 0.015), rot_deg=(78, 0, -24),
                   bevel_caps=0.008, swatch="wood_light")
    for ox, oz, sw in ((-0.024, 0.02, "rose_red"), (0.024, 0.02, "tulip_yellow"), (0.0, -0.022, "sky_pastel")):
        b.add_sphere(0.018, loc=(-0.16 + ox, -0.275, 0.015 + oz), u_segs=6, v_segs=4, swatch=sw)
    return b.build_object(ground_to_zero=False)


def build_prop_artisan_palette():
    """Chunky wooden painter's palette with colorful paint dabs & mini brush held in Hand_R."""
    b = Pack2Builder("A_Prop_Artisan_Palette")
    cx, cy, cz = -0.10, -0.13, 0.06
    b.add_sphere((0.14, 0.028, 0.112), loc=(cx, cy, cz),
                 rot_deg=(-14, -16, 18), u_segs=18, v_segs=10, swatch="wood_light")
    for ox, oz, sw in ((-0.055, 0.035, "rose_red"), (0.0, 0.055, "tulip_yellow"),
                       (0.055, 0.025, "sky_pastel"), (0.045, -0.035, "sprout_green")):
        b.add_sphere(0.024, loc=(cx + ox, cy - 0.022, cz + oz), u_segs=8, v_segs=6, swatch=sw)
    # Mini paintbrush angled cleanly outward
    b.add_capsule((-0.02, -0.02, -0.06), (cx - 0.06, cy - 0.08, cz + 0.14), 0.016, 0.014, segs=8, swatch="wood_dark")
    b.add_sphere((0.024, 0.024, 0.040), loc=(cx - 0.07, cy - 0.09, cz + 0.165), u_segs=8, v_segs=6, swatch="sakura_deep")
    return b.build_object(ground_to_zero=False)


def build_hat_patissier():
    """Adorable strawberry-cream pleated Patissier Cap with pink ribbon bow & tiny strawberry!"""
    b = Pack2Builder("A_Hat_Patissier")
    prof = [
        (0.22, -0.084), (0.285, -0.096), (0.30, -0.068), (0.315, 0.015),
        (0.295, 0.095), (0.20, 0.148), (0.0, 0.162),
    ]
    b.add_lathe(prof, segs=30, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="wall_peach")
    # Frilly cream headband + sakura ribbon bow on front-right
    b.add_torus(0.292, 0.024, major_segs=28, minor_segs=6, loc=(0, 0, -0.066),
                scale=(1.08, 0.98, 1.0), swatch="sakura_deep")
    # Scalloped whipped-cream crown ruffle
    for i in range(8):
        a = 2.0 * math.pi * i / 8.0
        b.add_sphere(0.092, loc=(math.cos(a) * 0.20, math.sin(a) * 0.18, 0.125), u_segs=10, v_segs=8, swatch="white_clean")
    # Cute mini strawberry topper on top!
    b.add_sphere((0.065, 0.065, 0.082), loc=(0, -0.02, 0.215), u_segs=10, v_segs=8, swatch="rose_red")
    b.add_sphere((0.052, 0.052, 0.022), loc=(0, -0.02, 0.280), u_segs=8, v_segs=6, swatch="sprout_green")
    return b.build_object(ground_to_zero=False)


def build_prop_patissier_milktea():
    """Chibi Boba Milk Tea Cup with cocoa pearls, cream lid & diagonal straw held in Hand_R!"""
    b = Pack2Builder("A_Prop_Patissier_MilkTea")
    cx, cy, cz = -0.09, -0.11, 0.04
    b.add_cylinder(0.065, 0.082, 0.165, segs=16, loc=(cx, cy, cz), bevel_caps=0.015, swatch="butter_wall")
    for i in range(6):
        a = 2.0 * math.pi * i / 6.0
        b.add_sphere(0.018, loc=(cx + math.cos(a) * 0.058, cy + math.sin(a) * 0.058, cz - 0.055),
                     u_segs=6, v_segs=4, swatch="sunflower_brown")
    b.add_torus(0.082, 0.014, major_segs=16, minor_segs=6, loc=(cx, cy, cz + 0.082), swatch="white_clean")
    b.add_sphere((0.078, 0.078, 0.055), loc=(cx, cy, cz + 0.095), u_segs=12, v_segs=8, swatch="white_clean")
    b.add_capsule((cx, cy, cz + 0.10), (cx - 0.05, cy - 0.02, cz + 0.22), 0.016, 0.016, segs=8, swatch="awning_red")
    return b.build_object(ground_to_zero=False)


def build_prop_clerk_abacus():
    """Cute chibi wooden shopkeeper Abacus with red & gold beads held cleanly outward in Hand_R!"""
    b = Pack2Builder("A_Prop_Clerk_Abacus")
    cx, cy, cz = -0.11, -0.13, 0.05
    b.add_rounded_box((0.20, 0.042, 0.15), loc=(cx, cy, cz), rot_deg=(12, -16, 18), bevel=0.014, swatch="wood_dark")
    b.add_rounded_box((0.15, 0.024, 0.105), loc=(cx, cy, cz), rot_deg=(12, -16, 18), bevel=0.006, swatch="cream_wall")
    for rx in (-0.045, 0.0, 0.045):
        for rz, sw in ((0.028, "awning_red"), (-0.025, "gold_bell")):
            b.add_sphere(0.020, loc=(cx + rx, cy - 0.018, cz + rz), u_segs=8, v_segs=6, swatch=sw)
    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# 2. COMPLEMENTARY COMMERCIAL STREET PROPS
# ---------------------------------------------------------------------------
def build_prop_milktea_standee():
    """1x1 sub-grid (<= 0.96m) cute 3D giant standing Boba Milk Tea menu sign with warm base glow!"""
    b = Pack2Builder("E_Prop_MilkTeaStandee")
    b.add_cylinder(0.38, 0.34, 0.22, segs=16, loc=(0, 0, 0.11), bevel_caps=0.04, swatch="stone_warm")
    b.add_torus(0.35, 0.045, major_segs=18, minor_segs=6, loc=(0, 0, 0.23), swatch="window_glow", mat_index=1)
    # Chunky 3D boba cup standee body
    b.add_cylinder(0.28, 0.36, 0.88, segs=20, loc=(0, 0, 0.66), bevel_caps=0.04, swatch="sakura_pink")
    for i in range(8):
        a = 2.0 * math.pi * i / 8.0
        b.add_sphere(0.072, loc=(math.cos(a) * 0.27, math.sin(a) * 0.27, 0.36), u_segs=8, v_segs=6, swatch="sunflower_brown")
    b.add_torus(0.36, 0.045, major_segs=20, minor_segs=6, loc=(0, 0, 1.10), swatch="white_clean")
    b.add_sphere((0.35, 0.35, 0.24), loc=(0, 0, 1.16), u_segs=16, v_segs=10, swatch="white_clean")
    b.add_capsule((0.0, 0.0, 1.18), (0.24, -0.06, 1.72), 0.068, 0.068, segs=10, swatch="awning_red")
    # Cute glowing front badge
    b.add_cylinder(0.15, 0.15, 0.06, segs=14, loc=(0, -0.33, 0.72), rot_deg=(90, 0, 0), swatch="window_glow", mat_index=1)
    return b.build_object(ground_to_zero=True)


def build_lamp_boutique_post():
    """1x1 sub-grid (<= 0.96m) pastel commercial boulevard lamp with twin floral hanging baskets!"""
    b = Pack2Builder("E_Lamp_BoutiquePost")
    b.add_cylinder(0.32, 0.26, 0.24, segs=14, loc=(0, 0, 0.12), bevel_caps=0.04, swatch="plaza_cream")
    b.add_cylinder(0.16, 0.12, 0.48, segs=12, loc=(0, 0, 0.46), bevel_caps=0.03, swatch="roof_slate")
    b.add_cylinder(0.075, 0.06, 2.05, segs=12, loc=(0, 0, 1.70), swatch="roof_slate")
    b.add_torus(0.14, 0.035, major_segs=16, minor_segs=6, loc=(0, 0, 2.70), swatch="gold_bell")
    # Warm glowing boutique globe lamp on top
    b.add_sphere(0.28, loc=(0, 0, 2.98), u_segs=16, v_segs=12, swatch="window_glow", mat_index=1)
    b.add_cylinder(0.26, 0.05, 0.16, segs=14, loc=(0, 0, 3.28), swatch="copper_warm")
    # Twin side scroll brackets hanging floral baskets (strictly inside +/- 0.46m!)
    for side in (-1.0, 1.0):
        b.add_bezier_tube((0, 0, 2.25), (side * 0.25, 0, 2.50), (side * 0.32, 0, 2.28),
                          0.028, 0.024, steps=8, segs=6, swatch="copper_warm")
        b.add_cylinder(0.095, 0.13, 0.15, segs=12, loc=(side * 0.32, 0, 2.12), bevel_caps=0.02, swatch="wood_light")
        b.add_flower_tuft((side * 0.32, 0, 2.16), scale=0.62, flower_sw="sakura_pink" if side < 0 else "tulip_yellow", num_blooms=4)
    return b.build_object(ground_to_zero=True)


def build_prop_bazaar_stall():
    """2x2 sub-grid (<= 1.96m) striped commercial souvenir & snack stall with warm glowing lantern!"""
    b = Pack2Builder("E_Prop_BazaarStall")
    b.add_rounded_box((1.72, 1.15, 0.78), loc=(0, 0.12, 0.39), bevel=0.06, swatch="wood_light")
    b.add_rounded_box((1.84, 1.28, 0.12), loc=(0, 0.12, 0.80), bevel=0.03, swatch="cream_wall")
    for sx in (-0.78, 0.78):
        for sy in (-0.36, 0.58):
            b.add_capsule((sx, sy, 0.78), (sx, sy, 2.08), 0.062, 0.055, segs=8, swatch="wood_mid")
    # Striped candy-bazaar canopy roof
    n_st = 7
    step = 1.88 / n_st
    for i in range(n_st):
        ax = -0.94 + (i + 0.5) * step
        sw = "maple_orange" if i % 2 == 0 else "white_clean"
        b.add_rounded_box((step * 1.02, 1.48, 0.12), loc=(ax, 0.08, 2.16), rot_deg=(16, 0, 0), bevel=0.03, swatch=sw)
        b.add_sphere((step * 0.45, 0.09, 0.09), loc=(ax, -0.62, 1.96), u_segs=8, v_segs=6, swatch=sw)
    # Colorful souvenir jars, blind-boxes & glowing lantern on counter!
    for ox, sw in ((-0.52, "sakura_pink"), (-0.18, "sky_pastel"), (0.18, "tulip_yellow"), (0.52, "candy_mint")):
        b.add_rounded_box((0.24, 0.24, 0.26), loc=(ox, -0.05, 0.98), rot_deg=(0, 0, ox * 24), bevel=0.03, swatch=sw)
    b.add_hanging_lantern((0.0, -0.32, 2.02), chain_len=0.14, scale=0.95, glow_idx=1)
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 2 Accessories & Commercial Props ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    hat_art = build_hat_artisan()
    prop_pal = build_prop_artisan_palette()
    hat_pat = build_hat_patissier()
    prop_tea = build_prop_patissier_milktea()
    prop_aba = build_prop_clerk_abacus()

    acc_list = [hat_art, prop_pal, hat_pat, prop_tea, prop_aba]
    for o in acc_list:
        audit_mesh_object(o)
        export_pack2_fbx(o, "Accessories")

    props_specs = [
        (os.path.join("Environment", "StreetProps"), build_prop_milktea_standee, 0.96, 0.96),
        (os.path.join("Environment", "Lamps"),       build_lamp_boutique_post,   0.98, 0.96),
        (os.path.join("Environment", "StreetProps"), build_prop_bazaar_stall,    1.96, 1.96),
    ]
    built_props = []
    for cat, fn, mw, md in props_specs:
        o = fn()
        audit_mesh_object(o, max_width=mw, max_depth=md)
        export_pack2_fbx(o, cat)
        built_props.append(o)

    save_pack2_blend("Pack2_Batch2_PropsAndAcc.blend")

    # Load Pilot A_Hat_Clerk for complete Clerk + Abacus preview row
    pilot_blend = os.path.join(PACK2_DIR, "Pack2_Pilot_PropsAndAcc.blend")
    with bpy.data.libraries.load(pilot_blend, link=False) as (df, dt):
        dt.objects = [n for n in df.objects if n == "A_Hat_Clerk"]
    hat_clerk = dt.objects[0]
    bpy.context.scene.collection.objects.link(hat_clerk)

    # 1) Render Batch 2 Accessories Fitting Sheet on real 1.0m Tuanzi (3 rows x 3 views)
    studio_objs, cam_obj = setup_studio(floor_radius=10.0)
    tmp_path = os.path.join(PACK2_PREVIEW_DIR, "_tmp_shot.png")
    for o in acc_list + built_props + [hat_clerk]:
        o.hide_render = True

    rig, t_objs = append_tuanzi_reference((0, 0, 0), 0.0)
    sp = next((o for o in t_objs if "Sprout" in o.name), None)
    if sp is not None:
        sp.hide_render = True

    fit_rows = [
        (hat_art,   prop_pal),
        (hat_pat,   prop_tea),
        (hat_clerk, prop_aba),
    ]
    cell = 420
    sheet_acc = np.zeros((cell * len(fit_rows), cell * 3, 4), dtype=np.float32)
    for r_idx, (ho, po) in enumerate(fit_rows):
        ho.hide_render = False
        po.hide_render = False
        ho.location = SOCKET_HEAD
        po.location = SOCKET_HAND_R
        bpy.context.view_layer.update()
        for c_idx, pos in enumerate([(0.0, -2.65, 0.88), (-1.65, -2.35, 1.05), (-2.55, 0.0, 0.92)]):
            aim_camera(cam_obj, pos, (-0.04, 0.0, 0.62), lens=54.0)
            sheet_acc[r_idx * cell:(r_idx + 1) * cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
        ho.hide_render = True
        po.hide_render = True

    save_pack2_sheet_png(sheet_acc, "Preview_Batch2_Accessories_Fit.png")

    for so in studio_objs + t_objs:
        if so.name in bpy.data.objects:
            bpy.data.objects.remove(so, do_unlink=True)

    # 2) Render 3 Commercial Street Props Day/Night alongside 1.0m Tuanzi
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

    save_pack2_sheet_png(sheet_props, "Preview_Batch2_Props_DayNight.png")

    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] Batch 2 Artisan/Patissier/Abacus Accessories & 3 Commercial Props ({VERSION}) complete!")


if __name__ == "__main__":
    main()
