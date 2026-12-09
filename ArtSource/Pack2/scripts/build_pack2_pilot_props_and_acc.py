"""
Art_Pack2 Pilot Accessories & Complementary Street Props
for 《唐唐笨笨团团镇》.

Accessories (exact v1.4 Tuanzi socket coordinates):
  - Socket_Head   = ( 0.000,  0.000, 1.000)
  - Socket_Hand_R = (-0.242, -0.004, 0.232)
  - Socket_Back   = ( 0.000,  0.155, 0.255)

Pilot Outfits:
  1. Scholar (B_ResearchInstitute):
       - A_Hat_Scholar            (Head: academic mortarboard cap + golden tassel)
       - A_Prop_Scholar_Flask     (Hand_R: glowing mint FairyGlow alchemy flask)
       - A_Prop_Scholar_Blueprint (Back: leather strap carrying rolled blueprint scrolls)
  2. Clerk / Barista (B_CornerCafe / B_ConvenienceStore):
       - A_Hat_Clerk              (Head: candy-mint striped sun-visor clerk cap + gold pin)
       - A_Prop_Clerk_Tray        (Hand_R: round wooden cafe tray with latte & berry tart)

Pilot Complementary Street Props:
  1. E_Prop_CafeUmbrellaSet   (2x2 sub-grid: outdoor bistro table, 2 chairs & striped parasol)
  2. E_Prop_DessertSignboard  (1x1 sub-grid: glowing cafe/dessert street menu signboard)
  3. E_Lamp_CommercialString  (2x1 sub-grid road-spanning warm commercial festoon light arch)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_pack2_pilot_props_and_acc.py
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
SOCKET_BACK   = ( 0.000,  0.155, 0.255)


# ---------------------------------------------------------------------------
# 1. PILOT PROFESSION ACCESSORIES
# ---------------------------------------------------------------------------
def build_hat_scholar():
    """Chibi Academic Mortarboard Cap with plump crown, tilted flat board & golden tassel."""
    b = Pack2Builder("A_Hat_Scholar")
    # Snug rounded skullcap sitting cleanly above face decal (z >= -0.095)
    prof = [
        (0.22, -0.088), (0.28, -0.098), (0.30, -0.072), (0.28, 0.005),
        (0.24, 0.075), (0.14, 0.115), (0.0, 0.125),
    ]
    b.add_lathe(prof, segs=30, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="roof_slate")
    b.add_torus(0.285, 0.020, major_segs=28, minor_segs=6, loc=(0, 0, -0.070),
                scale=(1.08, 0.98, 1.0), swatch="gold_bell")
    # Rounded square mortarboard tilted gently back so silhouette pops from front/3-4 camera
    b.add_rounded_box((0.52, 0.50, 0.048), loc=(0, 0.02, 0.128), rot_deg=(-8, 0, 45),
                      bevel=0.018, segments=2, swatch="iron_dark")
    b.add_sphere(0.036, loc=(0, 0.02, 0.160), u_segs=10, v_segs=8, swatch="gold_bell")
    # Draping golden cord + fluffy tassel hanging clear of right temple (-X)
    b.add_bezier_tube((0.0, 0.02, 0.160), (-0.24, -0.08, 0.155), (-0.31, -0.14, 0.04),
                      0.014, 0.012, steps=8, segs=6, swatch="gold_bell")
    b.add_cylinder(0.024, 0.036, 0.085, segs=10, loc=(-0.31, -0.14, -0.01), bevel_caps=0.01, swatch="gold_bell")
    return b.build_object(ground_to_zero=False)


def build_prop_scholar_flask():
    """Glowing mint FairyGlow alchemy Erlenmeyer flask held cleanly outward in Hand_R."""
    b = Pack2Builder("A_Prop_Scholar_Flask")
    # Positioned cleanly outward (-X, -Y) to avoid Tuanzi cheek clipping
    cx, cy = -0.10, -0.12
    b.add_sphere((0.086, 0.086, 0.078), loc=(cx, cy, 0.02), u_segs=14, v_segs=10, swatch="fairy_glow", mat_index=2)
    b.add_cylinder(0.034, 0.038, 0.11, segs=12, loc=(cx, cy, 0.115), bevel_caps=0.01, swatch="fairy_glow", mat_index=2)
    b.add_torus(0.042, 0.014, major_segs=14, minor_segs=6, loc=(cx, cy, 0.165), swatch="copper_warm")
    b.add_cylinder(0.028, 0.034, 0.048, segs=10, loc=(cx, cy, 0.195), bevel_caps=0.008, swatch="wood_light")
    # Cute brass grip collar around neck
    b.add_capsule((-0.02, -0.02, 0.02), (cx + 0.04, cy + 0.04, 0.09), 0.014, 0.014, segs=6, swatch="copper_warm")
    return b.build_object(ground_to_zero=False)


def build_prop_scholar_blueprint():
    """Scholar rolled blueprint scrolls & brass spyglass backpack seated cleanly at Socket_Back."""
    b = Pack2Builder("A_Prop_Scholar_Blueprint")
    b.add_rounded_box((0.26, 0.14, 0.24), loc=(0, 0.06, 0.04), bevel=0.045, swatch="leather_tan")
    b.add_rounded_box((0.24, 0.15, 0.08), loc=(0, 0.065, 0.11), bevel=0.02, swatch="roof_slate")
    # Twin rolled blueprint scrolls across top (+Y behind back)
    for cz, yaw, sw in ((0.20, 12, "sky_pastel"), (0.28, -8, "white_clean")):
        b.add_cylinder(0.048, 0.048, 0.34, segs=14, loc=(0, 0.08, cz), rot_deg=(0, 90, yaw),
                       bevel_caps=0.015, swatch=sw)
        b.add_torus(0.052, 0.012, major_segs=14, minor_segs=6, loc=(0, 0.08, cz),
                    rot_deg=(0, 90, yaw), swatch="awning_red")
    # Little gold buckle
    b.add_sphere(0.026, loc=(0, 0.14, 0.06), u_segs=8, v_segs=6, swatch="gold_bell")
    return b.build_object(ground_to_zero=False)


def build_hat_clerk():
    """Cheerful candy-mint & cream clerk/barista cap with curved visor and gold badge."""
    b = Pack2Builder("A_Hat_Clerk")
    prof = [
        (0.24, -0.100), (0.30, -0.112), (0.315, -0.072), (0.30, -0.005),
        (0.285, 0.068), (0.21, 0.125), (0.11, 0.155), (0.0, 0.165),
    ]
    b.add_lathe(prof, segs=30, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="candy_mint")
    b.add_torus(0.300, 0.024, major_segs=28, minor_segs=6, loc=(0, 0, -0.068),
                scale=(1.08, 0.98, 1.0), swatch="white_clean")
    # Curved forward sun visor pointing -Y
    b.add_sphere((0.26, 0.21, 0.036), loc=(0, -0.295, -0.102), rot_deg=(16, 0, 0),
                 u_segs=18, v_segs=10, swatch="wood_dark")
    # Cute top pom button & golden coffee-star emblem
    b.add_sphere(0.042, loc=(0, 0, 0.172), u_segs=10, v_segs=8, swatch="awning_red")
    b.add_cylinder(0.055, 0.055, 0.028, segs=14, loc=(0, -0.300, 0.012), rot_deg=(82, 0, 0),
                   bevel_caps=0.008, swatch="gold_bell")
    return b.build_object(ground_to_zero=False)


def build_prop_clerk_tray():
    """Round wooden cafe serving tray with steaming latte cup & berry tart held in Hand_R."""
    b = Pack2Builder("A_Prop_Clerk_Tray")
    tx, ty, tz = -0.14, -0.16, 0.04
    # Tray held cleanly forward-outward from right hand
    b.add_cylinder(0.14, 0.155, 0.026, segs=18, loc=(tx, ty, tz), bevel_caps=0.01, swatch="wood_light")
    b.add_torus(0.148, 0.014, major_segs=18, minor_segs=6, loc=(tx, ty, tz + 0.012), swatch="wood_mid")
    # Cute espresso cup & latte foam
    b.add_cylinder(0.042, 0.048, 0.075, segs=12, loc=(tx - 0.045, ty - 0.015, tz + 0.052),
                   bevel_caps=0.01, swatch="white_clean")
    b.add_cylinder(0.038, 0.038, 0.014, segs=10, loc=(tx - 0.045, ty - 0.015, tz + 0.088), swatch="sunflower_brown")
    # Mini strawberry dessert tart on tray
    b.add_cylinder(0.044, 0.048, 0.038, segs=12, loc=(tx + 0.055, ty + 0.018, tz + 0.034),
                   bevel_caps=0.008, swatch="bread_crust")
    b.add_sphere(0.028, loc=(tx + 0.055, ty + 0.018, tz + 0.062), u_segs=8, v_segs=6, swatch="rose_red")
    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# 2. PILOT COMPLEMENTARY STREET PROPS (Common 3 Materials)
# ---------------------------------------------------------------------------
def build_prop_cafe_umbrella_set():
    """2x2 sub-grid (<= 1.96m) outdoor cafe parasol + bistro table + 2 chairs + coffee cups."""
    b = Pack2Builder("E_Prop_CafeUmbrellaSet")
    b.add_cafe_umbrella_set((0.0, 0.0, 0.0), umbrella_sw="candy_mint", stripe_sw="white_clean",
                            has_chairs=True, scale=0.84)
    return b.build_object(ground_to_zero=True)


def build_prop_dessert_signboard():
    """1x1 sub-grid (<= 0.96m) double-sided glowing cafe & dessert menu stand."""
    b = Pack2Builder("E_Prop_DessertSignboard")
    b.add_cylinder(0.28, 0.24, 0.16, segs=12, loc=(0, 0, 0.08), bevel_caps=0.04, swatch="stone_warm")
    for sx in (-0.30, 0.30):
        b.add_capsule((sx, 0, 0.12), (sx, 0, 1.58), 0.052, 0.045, segs=8, swatch="wood_dark")
    b.add_rounded_box((0.76, 0.14, 0.72), loc=(0, 0, 1.06), bevel=0.04, swatch="wood_mid")
    b.add_rounded_box((0.60, 0.16, 0.56), loc=(0, 0, 1.06), bevel=0.02, swatch="window_glow", mat_index=1)
    # Cute mini coffee cup silhouette badge on both front & back
    for sy in (-0.09, 0.09):
        b.add_cylinder(0.11, 0.13, 0.18, segs=14, loc=(0, sy, 1.04), bevel_caps=0.02, swatch="sakura_pink")
        b.add_sphere(0.06, loc=(0, sy, 1.18), u_segs=8, v_segs=6, swatch="white_clean")
    # Little pitched shingle cap
    b.add_rounded_box((0.88, 0.36, 0.12), loc=(0, -0.10, 1.62), rot_deg=(24, 0, 0), bevel=0.03, swatch="awning_red")
    b.add_rounded_box((0.88, 0.36, 0.12), loc=(0,  0.10, 1.62), rot_deg=(-24, 0, 0), bevel=0.03, swatch="awning_red")
    return b.build_object(ground_to_zero=True)


def build_lamp_commercial_string():
    """2x1 sub-grid (2.35m span) wrought-iron & copper commercial boulevard string-light arch!"""
    b = Pack2Builder("E_Lamp_CommercialString")
    for side in (-1.0, 1.0):
        px = side * 1.12
        b.add_cylinder(0.24, 0.20, 0.28, segs=12, loc=(px, 0, 0.14), bevel_caps=0.04, swatch="stone_light")
        b.add_cylinder(0.10, 0.085, 2.85, segs=12, loc=(px, 0, 1.66), bevel_caps=0.03, swatch="iron_dark")
        b.add_torus(0.12, 0.03, major_segs=14, minor_segs=6, loc=(px, 0, 3.04), swatch="copper_warm")
        b.add_sphere(0.13, loc=(px, 0, 3.16), u_segs=10, v_segs=8, swatch="gold_bell")
        # Decorative side lantern on each post
        b.add_capsule((px, 0, 2.55), (px - side * 0.28, 0, 2.55), 0.035, 0.03, segs=6, swatch="iron_dark")
        b.add_hanging_lantern((px - side * 0.26, 0, 2.55), chain_len=0.10, scale=0.82, glow_idx=1)

    # Graceful arched wrought-iron top scroll + warm festoon string lights (clear >= 2.4m headroom!)
    b.add_bezier_tube((-1.12, 0, 3.04), (0, 0, 3.68), (1.12, 0, 3.04), 0.055, 0.055, steps=16, segs=10, swatch="iron_dark")
    b.add_bezier_tube((-1.12, 0, 2.94), (0, 0, 2.58), (1.12, 0, 2.94), 0.025, 0.025, steps=14, segs=8, swatch="copper_warm")

    for i, t in enumerate(np.linspace(0.14, 0.86, 7)):
        mt = 1.0 - t
        lx = (-1.12) * mt * mt + 1.12 * t * t
        lz = 2.94 * mt * mt + 2.58 * 2.0 * mt * t + 2.94 * t * t
        b.add_sphere(0.12, loc=(lx, 0, lz - 0.14), u_segs=10, v_segs=8, swatch="window_glow", mat_index=1)
        b.add_cylinder(0.05, 0.07, 0.06, segs=8, loc=(lx, 0, lz - 0.04), swatch="copper_warm")

    # Center coffee/shop medallion plaque hanging from top arch
    b.add_cylinder(0.24, 0.24, 0.08, segs=16, loc=(0, 0, 3.30), rot_deg=(90, 0, 0), bevel_caps=0.02, swatch="copper_warm")
    b.add_cylinder(0.18, 0.18, 0.10, segs=14, loc=(0, 0, 3.30), rot_deg=(90, 0, 0), swatch="fairy_glow", mat_index=2)
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Pilot Accessories & Street Props ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    outfits = [
        ("Scholar_Flask",     build_hat_scholar, build_prop_scholar_flask,     "hand_r"),
        ("Scholar_Blueprint", build_hat_scholar, build_prop_scholar_blueprint, "back"),
        ("Clerk_Tray",        build_hat_clerk,   build_prop_clerk_tray,        "hand_r"),
    ]
    built_acc = {}
    for role, h_fn, p_fn, sock in outfits:
        h_name = h_fn.__name__
        if h_name not in built_acc:
            ho = h_fn()
            audit_mesh_object(ho)
            export_pack2_fbx(ho, "Accessories")
            built_acc[h_name] = ho
        else:
            ho = built_acc[h_name]
        po = p_fn()
        audit_mesh_object(po)
        export_pack2_fbx(po, "Accessories")
        built_acc[po.name] = po

    props = [
        (os.path.join("Environment", "StreetProps"), build_prop_cafe_umbrella_set, 1.96, 1.96),
        (os.path.join("Environment", "StreetProps"), build_prop_dessert_signboard, 0.96, 0.96),
        (os.path.join("Environment", "Lamps"),       build_lamp_commercial_string, 2.76, 0.96),
    ]
    built_props = []
    for cat, fn, mw, md in props:
        o = fn()
        audit_mesh_object(o, max_width=mw, max_depth=md)
        export_pack2_fbx(o, cat)
        built_props.append(o)

    save_pack2_blend("Pack2_Pilot_PropsAndAcc.blend")

    # 1) Render Accessories Fitting Sheet on REAL 1.0m v1.4 Tuanzi!
    studio_objs, cam_obj = setup_studio(floor_radius=10.0)
    tmp_path = os.path.join(PACK2_PREVIEW_DIR, "_tmp_shot.png")
    for o in list(built_acc.values()) + built_props:
        o.hide_render = True

    rig, t_objs = append_tuanzi_reference((0, 0, 0), 0.0)
    default_sprout = next((o for o in t_objs if "Sprout" in o.name), None)
    if default_sprout is not None:
        default_sprout.hide_render = True

    cell = 420
    # 2 rows (Scholar Front/Back, Clerk Front/Side) x 3 views (Front, 3/4 Hero, Side/Rear)
    fit_rows = [
        (built_acc["build_hat_scholar"], built_acc["A_Prop_Scholar_Flask"],     "hand_r", False),
        (built_acc["build_hat_scholar"], built_acc["A_Prop_Scholar_Blueprint"], "back",   True),
        (built_acc["build_hat_clerk"],   built_acc["A_Prop_Clerk_Tray"],        "hand_r", False),
    ]
    sheet_acc = np.zeros((cell * len(fit_rows), cell * 3, 4), dtype=np.float32)
    for r_idx, (ho, po, sock, show_rear) in enumerate(fit_rows):
        ho.hide_render = False
        po.hide_render = False
        ho.location = SOCKET_HEAD
        po.location = SOCKET_HAND_R if sock == "hand_r" else SOCKET_BACK
        bpy.context.view_layer.update()

        views = [
            (0.0, -2.65, 0.88),
            (-1.65, -2.35, 1.05),
            ((-1.95, 1.65, 1.05) if show_rear else (-2.55, 0.0, 0.92)),
        ]
        for c_idx, pos in enumerate(views):
            aim_camera(cam_obj, pos, (-0.04, 0.0, 0.62), lens=54.0)
            sheet_acc[r_idx * cell:(r_idx + 1) * cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
        ho.hide_render = True
        po.hide_render = True

    save_pack2_sheet_png(sheet_acc, "Preview_Pilot_Pack2_Accessories_Fit.png")

    # 2) Render Pilot Street Props Day/Night alongside 1.0m Tuanzi!
    for so in studio_objs + t_objs:
        if so.name in bpy.data.objects:
            bpy.data.objects.remove(so, do_unlink=True)

    cw, ch = 460, 440
    sheet_props = np.zeros((ch * 2, cw * 3, 4), dtype=np.float32)
    for row_idx, night_mode in enumerate((False, True)):
        st_objs, cam_p = setup_studio(floor_radius=16.0, night_mode=night_mode)
        rig_p, tp_objs = append_tuanzi_reference((0.88, -0.25, 0.0), -18.0)
        for c_idx, o in enumerate(built_props):
            o.hide_render = False
            rig_p.location = (0.0, -0.35, 0.0) if "CommercialString" in o.name else (0.95, -0.35, 0.0)
            bpy.context.view_layer.update()
            dist = 6.8 if "CommercialString" in o.name else 5.4
            tz = 1.65 if "CommercialString" in o.name else 1.05
            aim_camera(cam_p, (dist * 0.45, -dist * 0.88, tz + 1.2), (0.0, 0.0, tz), lens=48.0)
            sheet_props[row_idx * ch:(row_idx + 1) * ch, c_idx * cw:(c_idx + 1) * cw, :] = render_to_numpy(cw, ch, tmp_path)
            o.hide_render = True
        for so in st_objs + tp_objs:
            if so.name in bpy.data.objects:
                bpy.data.objects.remove(so, do_unlink=True)

    save_pack2_sheet_png(sheet_props, "Preview_Pilot_Pack2_Props_DayNight.png")

    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] Pilot Accessories & Street Props ({VERSION}) complete!")


if __name__ == "__main__":
    main()
