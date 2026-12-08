"""
Art_Pack2 Pilot Building 2 — B_CornerCafe Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 6.0m x 6.0m (3x3 primary 2m grid cells; geometry strictly centered <= 5.96m x 5.96m)
  - Doorway scale: Calibrated for 1.0m Tuanzi (door ~1.62 - 1.74m)
  - Signature silhouette: Giant steaming latte-art coffee cup / copper Moka pot rooftop crown,
    cocoa/mint/berry mansard & dome roofs, tall glowing cafe windows, A-frame chalkboard easel,
    and shaded outdoor cafe umbrella bistro terrace (clearly distinct from B_CozyBakery!).
  - Progression:
      Lv1: Cozy street-corner espresso kiosk + serving counter + chalkboard easel + cup crown (~3.9 - 4.4m)
      Lv2: Expanded corner café house + striped awning + outdoor cafe umbrella bistro set (~4.6 - 5.2m)
      Lv3: Two-story European corner café + upper arched windows/flowerboxes + bistro patio (~5.4 - 6.1m)
      Lv4: Grand fairytale corner café mansion + 2nd-story balcony/turret + festive lights + twin tables (~6.2 - 6.9m)
  - Variants A / B / C / D:
      A: Espresso & Cream Corner Cafe (cream wall + cocoa roof + red awning + giant white latte cup)
      B: Matcha Mint Terrace Cafe (mint wall + sage roof + corner turret + giant matcha latte cup)
      C: Sakura Rose Latte Pavilion (blush wall + berry dome + pink awning + strawberry latte cup)
      D: Copper Moka Roastery (butter wall + caramel roof + roasting flue + giant copper Moka pot!)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_corner_cafe.py
"""
import os
import sys
import math
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack2_common import (  # noqa: E402
    VERSION,
    Pack2Builder,
    clear_scene,
    sync_pack2_palette_texture,
    export_pack2_fbx,
    save_pack2_blend,
    audit_mesh_object,
    render_16matrix_sheet,
)

THEMES = {
    "A": {"wall": "cream_wall",  "roof": "sunflower_brown", "awning": "awning_red",  "cup": "white_clean", "shutter": "roof_sage",       "umbrella": "awning_red",  "flower": "rose_red"},
    "B": {"wall": "wall_mint",   "roof": "roof_sage",       "awning": "candy_mint",  "cup": "candy_mint",  "shutter": "roof_slate",      "umbrella": "candy_mint",  "flower": "tulip_yellow"},
    "C": {"wall": "wall_peach",  "roof": "mushroom_berry",  "awning": "sakura_deep", "cup": "sakura_pink", "shutter": "lavender_purple", "umbrella": "sakura_pink", "flower": "sakura_deep"},
    "D": {"wall": "butter_wall", "roof": "roof_caramel",    "awning": "copper_warm", "cup": "copper_warm", "shutter": "wood_mid",        "umbrella": "wheat_gold",  "flower": "tulip_coral"},
}


def add_coffee_cup_crown(b, loc, scale=1.0, cup_sw="white_clean", foam_sw="cream_wall", rot_z_deg=0.0):
    """Iconic giant steaming latte coffee cup + saucer crowning the Corner Cafe roof!"""
    x, y, z = loc
    s = scale
    # Saucer
    b.add_cylinder(0.68 * s, 0.80 * s, 0.14 * s, segs=22, loc=(x, y, z + 0.07 * s), bevel_caps=0.04, swatch="plaza_cream")
    # Chubby ceramic mug body
    b.add_cylinder(0.46 * s, 0.56 * s, 0.72 * s, segs=22, loc=(x, y, z + 0.46 * s), bevel_caps=0.06, swatch=cup_sw)
    # Curved mug handle on +X
    ang = math.radians(rot_z_deg)
    hx, hy = math.cos(ang) * 0.54 * s, math.sin(ang) * 0.54 * s
    b.add_torus(0.22 * s, 0.065 * s, major_segs=16, minor_segs=6,
                loc=(x + hx, y + hy, z + 0.48 * s), rot_deg=(90, 0, rot_z_deg + 90), swatch=cup_sw)
    # Rich espresso surface + swirling latte cream foam puff!
    b.add_cylinder(0.48 * s, 0.48 * s, 0.08 * s, segs=18, loc=(x, y, z + 0.78 * s), swatch="sunflower_brown")
    b.add_sphere((0.30 * s, 0.24 * s, 0.14 * s), loc=(x, y, z + 0.84 * s), u_segs=12, v_segs=8, swatch=foam_sw)
    b.add_sphere((0.14 * s, 0.14 * s, 0.09 * s), loc=(x + 0.08 * s, y - 0.06 * s, z + 0.90 * s), u_segs=10, v_segs=6, swatch=foam_sw)
    # Cute floating steam cloud puffs rising above cup!
    b.add_sphere(0.14 * s, loc=(x - 0.08 * s, y, z + 1.12 * s), u_segs=10, v_segs=8, swatch="white_clean")
    b.add_sphere(0.18 * s, loc=(x + 0.10 * s, y + 0.04 * s, z + 1.38 * s), u_segs=10, v_segs=8, swatch="white_clean")


def add_moka_pot_crown(b, loc, scale=1.0, body_sw="copper_warm"):
    """Distinctive cozy octagonal/tapered copper Italian Moka Espresso Maker rooftop sculpture for Var D!"""
    x, y, z = loc
    s = scale
    b.add_cylinder(0.56 * s, 0.40 * s, 0.48 * s, segs=10, loc=(x, y, z + 0.24 * s), bevel_caps=0.05, swatch=body_sw)
    b.add_torus(0.40 * s, 0.055 * s, major_segs=14, minor_segs=6, loc=(x, y, z + 0.48 * s), swatch="iron_dark")
    b.add_cylinder(0.38 * s, 0.48 * s, 0.52 * s, segs=10, loc=(x, y, z + 0.74 * s), bevel_caps=0.04, swatch=body_sw)
    b.add_cylinder(0.49 * s, 0.14 * s, 0.24 * s, segs=10, loc=(x, y, z + 1.08 * s), bevel_caps=0.03, swatch=body_sw)
    b.add_sphere(0.11 * s, loc=(x, y, z + 1.24 * s), u_segs=10, v_segs=8, swatch="wood_dark")
    # Handle & spout
    b.add_bezier_tube((x + 0.40 * s, y, z + 0.88 * s), (x + 0.74 * s, y, z + 0.72 * s), (x + 0.48 * s, y, z + 0.34 * s),
                      0.055 * s, 0.05 * s, steps=8, segs=8, swatch="iron_dark")
    b.add_capsule((x - 0.42 * s, y, z + 0.88 * s), (x - 0.62 * s, y, z + 1.04 * s), 0.06 * s, 0.035 * s, segs=8, swatch=body_sw)
    b.add_sphere(0.14 * s, loc=(x - 0.12 * s, y, z + 1.45 * s), u_segs=10, v_segs=8, swatch="white_clean")


def add_coffee_sign(b, loc, scale=1.0, rot_z_deg=0.0, accent_sw="sunflower_brown"):
    """Rounded hanging/mounted cafe signboard with sculpted golden coffee bean emblem."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((1.32 * scale, 0.14 * scale, 0.62 * scale), loc=wpos((0, 0, 0)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.05 * scale, swatch="wood_dark")
    b.add_rounded_box((1.14 * scale, 0.08 * scale, 0.46 * scale), loc=wpos((0, -0.05 * scale, 0)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.02 * scale, swatch="window_glow", mat_index=1)
    # Sculpted coffee bean centerpiece
    b.add_sphere((0.24 * scale, 0.10 * scale, 0.17 * scale), loc=wpos((0, -0.10 * scale, 0)),
                 rot_deg=(0, 18, rot_z_deg), u_segs=12, v_segs=8, swatch=accent_sw)
    b.add_rounded_box((0.26 * scale, 0.05 * scale, 0.04 * scale), loc=wpos((0, -0.16 * scale, 0)),
                      rot_deg=(0, 18, rot_z_deg), bevel=0.01 * scale, swatch="cream_wall")


def add_chalkboard_easel(b, loc, rot_z_deg=22.0, accent_sw="sakura_pink"):
    """Chibi sidewalk A-frame cafe menu chalkboard sized next to 1.0m Tuanzi."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((0.68, 0.10, 0.96), loc=wpos((0, -0.10, 0.48)), rot_deg=(-12, 0, rot_z_deg), bevel=0.03, swatch="wood_mid")
    b.add_rounded_box((0.68, 0.10, 0.96), loc=wpos((0,  0.10, 0.48)), rot_deg=( 12, 0, rot_z_deg), bevel=0.03, swatch="wood_mid")
    b.add_rounded_box((0.54, 0.06, 0.72), loc=wpos((0, -0.15, 0.52)), rot_deg=(-12, 0, rot_z_deg), bevel=0.02, swatch="iron_dark")
    b.add_sphere(0.10, loc=wpos((0, -0.18, 0.66)), u_segs=8, v_segs=6, swatch=accent_sw)
    b.add_rounded_box((0.36, 0.04, 0.04), loc=wpos((0, -0.16, 0.42)), rot_deg=(-12, 0, rot_z_deg), bevel=0.01, swatch="white_clean")


def add_cafe_serving_window(b, loc, width=1.62, height=1.14, rot_z_deg=0.0, frame_sw="wood_dark"):
    """Warm glowing cafe display & counter window with espresso cups on outdoor ledge."""
    b.add_tall_shop_window(loc, width=width, height=height, rot_z_deg=rot_z_deg, frame_sw=frame_sw)

    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    for ox, sw in ((-width * 0.28, "white_clean"), (0.0, "sakura_pink"), (width * 0.28, "candy_mint")):
        b.add_cylinder(0.068, 0.075, 0.11, segs=10, loc=wpos((ox, -0.16, -height * 0.52 + 0.10)),
                       bevel_caps=0.015, swatch=sw)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR CORNER CAFE (6x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_cafe_lv1(var):
    b = Pack2Builder(f"B_CornerCafe_Lv1_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 1, has_steps=False)

    if var == "A":
        top = b.add_chibi_wing((0.0, 0.42, z0), (3.45, 2.55, 2.22), th["wall"], th["roof"], "mansard", "wood_dark")
        add_coffee_cup_crown(b, (0.0, 0.42, top - 0.06), scale=0.88, cup_sw=th["cup"])
        b.add_arched_door((-0.92, 0.42 - 1.26, z0), width=1.10, height=1.62)
        add_cafe_serving_window(b, (0.62, 0.42 - 1.26, z0 + 1.15), width=1.45, height=1.02)
        b.add_striped_canopy((0.62, 0.42 - 1.32, z0 + 1.96), width=1.74, depth=0.76, sw_a=th["awning"])
        add_chalkboard_easel(b, (-1.85, -1.48, z0), rot_z_deg=24, accent_sw=th["flower"])
        b.add_flower_tuft((1.82, -1.55, z0), scale=1.20, flower_sw=th["flower"])

    elif var == "B":
        top = b.add_chibi_wing((-0.28, 0.42, z0), (3.25, 2.52, 2.20), th["wall"], th["roof"], "hip", "wood_mid")
        add_coffee_cup_crown(b, (-0.28, 0.42, top - 0.08), scale=0.86, cup_sw=th["cup"], foam_sw="wall_mint")
        b.add_arched_door((-1.05, 0.42 - 1.25, z0), width=1.10, height=1.62)
        add_cafe_serving_window(b, (0.45, 0.42 - 1.25, z0 + 1.14), width=1.42, height=1.00, frame_sw="wood_mid")
        b.add_striped_canopy((0.45, 0.42 - 1.30, z0 + 1.94), width=1.72, depth=0.76, sw_a=th["awning"])
        add_coffee_sign(b, (-0.28, 0.42 - 1.32, z0 + 2.58), scale=0.88)
        b.add_cafe_umbrella_set((1.65, -1.35, z0), umbrella_sw=th["umbrella"], has_chairs=False, scale=0.82)

    elif var == "C":
        top = b.add_chibi_wing((0.0, 0.42, z0), (3.35, 2.55, 2.20), th["wall"], th["roof"], "dome", "wood_mid")
        add_coffee_cup_crown(b, (0.0, 0.42, top - 0.14), scale=0.92, cup_sw=th["cup"], foam_sw="white_clean")
        b.add_arched_door((0.88, 0.42 - 1.26, z0), width=1.10, height=1.62)
        add_cafe_serving_window(b, (-0.65, 0.42 - 1.26, z0 + 1.14), width=1.42, height=1.00, frame_sw="wood_mid")
        b.add_striped_canopy((-0.65, 0.42 - 1.32, z0 + 1.94), width=1.70, depth=0.76, sw_a=th["awning"])
        add_chalkboard_easel(b, (1.82, -1.45, z0), rot_z_deg=-22, accent_sw=th["flower"])
        b.add_flower_tuft((-1.82, -1.55, z0), scale=1.25, flower_sw=th["flower"], num_blooms=4)

    else:  # var == "D"
        top = b.add_chibi_wing((-0.25, 0.42, z0), (3.25, 2.52, 2.20), th["wall"], th["roof"], "gable", "wood_dark")
        add_moka_pot_crown(b, (-0.25, 0.42, top - 0.08), scale=0.92, body_sw="copper_warm")
        b.add_arched_door((-1.02, 0.42 - 1.25, z0), width=1.10, height=1.62)
        add_cafe_serving_window(b, (0.45, 0.42 - 1.25, z0 + 1.14), width=1.42, height=1.00)
        b.add_striped_canopy((0.45, 0.42 - 1.30, z0 + 1.94), width=1.68, depth=0.74, sw_a="roof_caramel")
        b.add_chimney((1.55, 0.65, z0 + 1.45), width=0.52, height=2.90, brick_sw="copper_warm", cap_sw="iron_dark", has_smoke_puff=True)
        b.add_rounded_box((0.68, 0.68, 0.35), loc=(1.55, 0.65, z0 + 0.18), bevel=0.05, swatch="stone_mid")
        b.add_rounded_box((0.60, 0.60, 0.12), loc=(1.55, 0.65, z0 + 1.55), bevel=0.03, swatch="iron_dark")
        add_chalkboard_easel(b, (-1.82, -1.42, z0), rot_z_deg=20, accent_sw=th["flower"])

    return b.build_object(ground_to_zero=True)


def build_cafe_lv2(var):
    b = Pack2Builder(f"B_CornerCafe_Lv2_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 2)

    if var == "A":
        top = b.add_chibi_wing((0.0, 0.55, z0), (3.95, 2.68, 2.40), th["wall"], th["roof"], "mansard", "wood_dark")
        add_coffee_cup_crown(b, (0.0, 0.55, top - 0.06), scale=1.04, cup_sw=th["cup"])
        b.add_arched_door((-1.08, 0.55 - 1.34, z0), width=1.14, height=1.66)
        add_cafe_serving_window(b, (0.68, 0.55 - 1.34, z0 + 1.18), width=1.72, height=1.06)
        b.add_striped_canopy((0.68, 0.55 - 1.40, z0 + 2.04), width=2.04, depth=0.86, sw_a=th["awning"])
        add_coffee_sign(b, (0.0, 0.55 - 1.42, z0 + 2.86), scale=0.98)
        b.add_cafe_umbrella_set((1.42, -1.58, z0), umbrella_sw=th["umbrella"], scale=0.90)
        add_chalkboard_easel(b, (-1.92, -1.55, z0), rot_z_deg=24, accent_sw=th["flower"])

    elif var == "B":
        top = b.add_chibi_wing((-0.38, 0.55, z0), (3.45, 2.65, 2.38), th["wall"], th["roof"], "hip", "wood_mid")
        add_coffee_cup_crown(b, (-0.38, 0.55, top - 0.08), scale=1.00, cup_sw=th["cup"], foam_sw="wall_mint")
        # Cute round corner turret on right!
        b.add_cylinder(0.86, 0.82, 2.65, segs=18, loc=(1.68, 0.52, z0 + 1.32), swatch="cream_wall")
        b.add_cylinder(1.04, 0.08, 1.15, segs=18, loc=(1.68, 0.52, z0 + 3.18), swatch=th["roof"])
        b.add_round_window((1.68, 0.52 - 0.82, z0 + 1.45), radius=0.30, has_flowerbox=True, flower_sw=th["flower"])
        b.add_arched_door((-1.15, 0.55 - 1.32, z0), width=1.14, height=1.66)
        add_cafe_serving_window(b, (0.35, 0.55 - 1.32, z0 + 1.18), width=1.45, height=1.04, frame_sw="wood_mid")
        b.add_striped_canopy((0.35, 0.55 - 1.38, z0 + 2.02), width=1.75, depth=0.84, sw_a=th["awning"])
        b.add_cafe_umbrella_set((-1.38, -1.58, z0), umbrella_sw=th["umbrella"], scale=0.90)

    elif var == "C":
        top = b.add_chibi_wing((0.0, 0.52, z0), (3.85, 2.68, 2.38), th["wall"], th["roof"], "dome", "wood_mid")
        add_coffee_cup_crown(b, (0.0, 0.52, top - 0.14), scale=1.08, cup_sw=th["cup"])
        b.add_arched_door((1.02, 0.52 - 1.34, z0), width=1.14, height=1.66)
        add_cafe_serving_window(b, (-0.68, 0.52 - 1.34, z0 + 1.18), width=1.62, height=1.04, frame_sw="wood_mid")
        b.add_striped_canopy((-0.68, 0.52 - 1.40, z0 + 2.02), width=1.94, depth=0.84, sw_a=th["awning"])
        b.add_cafe_umbrella_set((-1.38, -1.58, z0), umbrella_sw=th["umbrella"], scale=0.90)
        b.add_picket_fence((0.85, -2.25, z0 - 0.10), (2.25, -2.25, z0 - 0.10), height=0.56, swatch="white_clean")
        b.add_flower_tuft((1.75, -1.68, z0), scale=1.35, flower_sw=th["flower"], num_blooms=5)

    else:  # var == "D"
        top = b.add_chibi_wing((-0.35, 0.52, z0), (3.55, 2.68, 2.38), th["wall"], th["roof"], "gable", "wood_dark")
        add_moka_pot_crown(b, (-0.35, 0.52, top - 0.08), scale=1.05, body_sw="copper_warm")
        b.add_arched_door((-1.15, 0.52 - 1.34, z0), width=1.14, height=1.66)
        add_cafe_serving_window(b, (0.42, 0.52 - 1.34, z0 + 1.18), width=1.55, height=1.04)
        b.add_striped_canopy((0.42, 0.52 - 1.40, z0 + 2.02), width=1.84, depth=0.84, sw_a="roof_caramel")
        b.add_chimney((1.82, 0.65, z0 + 1.65), width=0.58, height=3.30, brick_sw="copper_warm", cap_sw="iron_dark", has_smoke_puff=True)
        b.add_rounded_box((0.76, 0.76, 0.42), loc=(1.82, 0.65, z0 + 0.21), bevel=0.06, swatch="stone_mid")
        b.add_rounded_box((0.66, 0.66, 0.12), loc=(1.82, 0.65, z0 + 1.85), bevel=0.03, swatch="iron_dark")
        b.add_cafe_umbrella_set((1.42, -1.58, z0), umbrella_sw=th["umbrella"], scale=0.90)
        add_chalkboard_easel(b, (-1.92, -1.55, z0), rot_z_deg=24, accent_sw=th["flower"])

    return b.build_object(ground_to_zero=True)


def build_cafe_lv3(var):
    b = Pack2Builder(f"B_CornerCafe_Lv3_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 3)

    if var == "A":
        # Two-story Classic Espresso Corner Cafe + Upper Balcony + Steaming Latte Cup Crown!
        b.add_chibi_wing((0.0, 0.55, z0), (4.35, 2.78, 2.25), th["wall"], th["roof"], "mansard", "wood_dark")
        top = b.add_chibi_wing((0.0, 0.55, z0 + 2.20), (3.55, 2.38, 1.72), "cream_wall", th["roof"], "mansard", "wood_dark")
        add_coffee_cup_crown(b, (0.0, 0.55, top - 0.04), scale=1.18, cup_sw=th["cup"])
        b.add_arched_door((-1.15, 0.55 - 1.38, z0), width=1.16, height=1.70)
        add_cafe_serving_window(b, (0.72, 0.55 - 1.38, z0 + 1.18), width=1.85, height=1.06)
        b.add_striped_canopy((0.72, 0.55 - 1.44, z0 + 2.04), width=2.18, depth=0.88, sw_a=th["awning"])
        add_coffee_sign(b, (0.0, 0.55 - 1.24, z0 + 4.38), scale=1.02)
        for sx in (-0.88, 0.88):
            b.add_arched_window((sx, 0.55 - 1.18, z0 + 3.08), width=0.72, height=0.88,
                                has_shutters=True, shutter_sw=th["shutter"], has_flowerbox=True, flower_sw=th["flower"])
        b.add_cafe_umbrella_set((-1.52, -1.62, z0), umbrella_sw=th["umbrella"], scale=0.88)
        b.add_cafe_umbrella_set(( 1.52, -1.62, z0), umbrella_sw="wheat_gold", scale=0.88)

    elif var == "B":
        # Two-story Mint Matcha Corner Bistro + Corner Turret!
        b.add_chibi_wing((-0.42, 0.55, z0), (3.55, 2.75, 2.25), th["wall"], th["roof"], "mansard", "wood_mid")
        top = b.add_chibi_wing((-0.42, 0.55, z0 + 2.20), (3.05, 2.35, 1.72), "cream_wall", th["roof"], "hip", "wood_mid")
        add_coffee_cup_crown(b, (-0.42, 0.55, top - 0.08), scale=1.12, cup_sw=th["cup"], foam_sw="wall_mint")
        # 2-story corner turret on right
        b.add_cylinder(0.92, 0.88, 4.10, segs=20, loc=(1.75, 0.48, z0 + 2.05), swatch="cream_wall")
        b.add_cylinder(1.14, 0.08, 1.25, segs=20, loc=(1.75, 0.48, z0 + 4.65), swatch=th["roof"])
        b.add_sphere(0.14, loc=(1.75, 0.48, z0 + 5.34), swatch="gold_bell")
        b.add_round_window((1.75, 0.48 - 0.88, z0 + 3.12), radius=0.34, has_flowerbox=True, flower_sw=th["flower"])
        b.add_round_window((1.75, 0.48 - 0.90, z0 + 1.38), radius=0.34)
        b.add_arched_door((-1.28, 0.55 - 1.36, z0), width=1.16, height=1.70)
        add_cafe_serving_window(b, (0.25, 0.55 - 1.36, z0 + 1.18), width=1.55, height=1.02, frame_sw="wood_mid")
        b.add_striped_canopy((0.25, 0.55 - 1.42, z0 + 2.04), width=1.86, depth=0.86, sw_a=th["awning"])
        b.add_arched_window((-0.42, 0.55 - 1.18, z0 + 3.08), width=0.84, height=0.90, has_flowerbox=True, flower_sw=th["flower"])
        b.add_cafe_umbrella_set((-1.48, -1.62, z0), umbrella_sw=th["umbrella"], scale=0.88)

    elif var == "C":
        # Two-story Sakura Rose Latte Pavilion + Dome Cup Crown + Garden Fence!
        b.add_chibi_wing((0.0, 0.52, z0), (4.15, 2.78, 2.25), th["wall"], th["roof"], "mansard", "wood_mid")
        top = b.add_chibi_wing((0.0, 0.52, z0 + 2.20), (3.25, 2.38, 1.68), "cream_wall", th["roof"], "dome", "wood_mid")
        add_coffee_cup_crown(b, (0.0, 0.52, top - 0.14), scale=1.22, cup_sw=th["cup"])
        b.add_arched_door((1.08, 0.52 - 1.38, z0), width=1.16, height=1.70)
        add_cafe_serving_window(b, (-0.72, 0.52 - 1.38, z0 + 1.18), width=1.76, height=1.04, frame_sw="wood_mid")
        b.add_striped_canopy((-0.72, 0.52 - 1.44, z0 + 2.04), width=2.06, depth=0.86, sw_a=th["awning"])
        for sx in (-0.82, 0.82):
            b.add_arched_window((sx, 0.52 - 1.18, z0 + 3.08), width=0.72, height=0.88, has_shutters=True, shutter_sw=th["shutter"])
        b.add_cafe_umbrella_set((-1.50, -1.62, z0), umbrella_sw=th["umbrella"], scale=0.88)
        add_chalkboard_easel(b, (1.68, -1.62, z0), rot_z_deg=-22, accent_sw=th["flower"])

    else:  # var == "D"
        # Two-story Copper Roastery & Moka House + Tall Copper Roaster Flue!
        b.add_chibi_wing((-0.42, 0.52, z0), (3.65, 2.78, 2.25), th["wall"], th["roof"], "mansard", "wood_dark")
        top = b.add_chibi_wing((-0.42, 0.52, z0 + 2.20), (3.15, 2.38, 1.72), "butter_wall", th["roof"], "gable", "wood_dark")
        add_moka_pot_crown(b, (-0.42, 0.52, top - 0.06), scale=1.22, body_sw="copper_warm")
        b.add_arched_door((-1.25, 0.52 - 1.38, z0), width=1.16, height=1.70)
        add_cafe_serving_window(b, (0.32, 0.52 - 1.38, z0 + 1.18), width=1.62, height=1.04)
        b.add_striped_canopy((0.32, 0.52 - 1.44, z0 + 2.04), width=1.92, depth=0.86, sw_a="roof_caramel")
        b.add_arched_window((-0.42, 0.52 - 1.18, z0 + 3.08), width=0.84, height=0.90, has_shutters=True, shutter_sw="roof_sage")
        b.add_chimney((1.88, 0.55, z0 + 2.10), width=0.68, height=4.15, brick_sw="copper_warm", cap_sw="iron_dark", has_smoke_puff=True)
        b.add_rounded_box((0.86, 0.86, 0.52), loc=(1.88, 0.55, z0 + 0.26), bevel=0.07, swatch="stone_mid")
        for cz in (1.65, 2.95):
            b.add_rounded_box((0.76, 0.76, 0.13), loc=(1.88, 0.55, z0 + cz), bevel=0.03, swatch="iron_dark")
        b.add_cafe_umbrella_set((1.42, -1.65, z0), umbrella_sw=th["umbrella"], scale=0.88)
        add_chalkboard_easel(b, (-1.85, -1.62, z0), rot_z_deg=24, accent_sw=th["flower"])

    return b.build_object(ground_to_zero=True)


def build_cafe_lv4(var):
    b = Pack2Builder(f"B_CornerCafe_Lv4_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 4)

    if var == "A":
        # GRAND ESPRESSO CORNER MANSION — 2-Story Terrace Balcony + Steaming Giant Cup + Twin Umbrellas!
        b.add_chibi_wing((0.0, 0.52, z0), (4.55, 2.88, 2.36), th["wall"], th["roof"], "mansard", "wood_dark")
        top = b.add_chibi_wing((0.0, 0.52, z0 + 2.32), (3.75, 2.42, 1.88), "cream_wall", th["roof"], "mansard", "wood_dark")
        add_coffee_cup_crown(b, (0.0, 0.52, top - 0.04), scale=1.36, cup_sw=th["cup"])
        b.add_arched_door((-1.18, 0.52 - 1.44, z0), width=1.18, height=1.74)
        add_cafe_serving_window(b, (0.72, 0.52 - 1.44, z0 + 1.20), width=1.96, height=1.10)
        b.add_striped_canopy((0.72, 0.52 - 1.50, z0 + 2.10), width=2.30, depth=0.92, sw_a=th["awning"])
        # Upper balcony terrace + glowing hanging lanterns!
        b.add_rounded_box((3.20, 0.68, 0.16), loc=(0.0, -0.92, z0 + 2.42), bevel=0.04, swatch="wood_dark")
        b.add_picket_fence((-1.50, -1.20, z0 + 2.48), (1.50, -1.20, z0 + 2.48), height=0.45, spacing=0.28, swatch="white_clean")
        for sx in (-0.96, 0.96):
            b.add_arched_window((sx, 0.52 - 1.20, z0 + 3.34), width=0.76, height=0.92,
                                has_shutters=True, shutter_sw=th["shutter"], has_flowerbox=True, flower_sw=th["flower"])
            b.add_hanging_lantern((sx * 1.45, -1.45, z0 + 2.08), chain_len=0.18, glow_idx=1)
        b.add_cafe_umbrella_set((-1.58, -1.68, z0), umbrella_sw=th["umbrella"], scale=0.88)
        b.add_cafe_umbrella_set(( 1.58, -1.68, z0), umbrella_sw="wheat_gold", scale=0.88)

    elif var == "B":
        # GRAND MATCHA MINT CONSERVATORY CAFE — Symmetrical Twin Corner Turrets + Giant Matcha Cup!
        b.add_chibi_wing((0.0, 0.52, z0), (3.80, 2.82, 2.34), th["wall"], th["roof"], "mansard", "wood_mid")
        top = b.add_chibi_wing((0.0, 0.52, z0 + 2.30), (3.15, 2.38, 1.84), "cream_wall", th["roof"], "hip", "wood_mid")
        add_coffee_cup_crown(b, (0.0, 0.52, top - 0.06), scale=1.28, cup_sw=th["cup"], foam_sw="wall_mint")
        for side in (-1.0, 1.0):
            tx = side * 1.82
            b.add_cylinder(0.80, 0.76, 4.35, segs=18, loc=(tx, 0.45, z0 + 2.18), swatch="cream_wall")
            b.add_cylinder(0.98, 0.08, 1.32, segs=18, loc=(tx, 0.45, z0 + 4.98), swatch=th["roof"])
            b.add_sphere(0.14, loc=(tx, 0.45, z0 + 5.70), swatch="gold_bell")
            b.add_round_window((tx, 0.45 - 0.78, z0 + 3.28), radius=0.30)
            b.add_round_window((tx, 0.45 - 0.80, z0 + 1.42), radius=0.30, has_flowerbox=True, flower_sw=th["flower"])
        b.add_arched_door((-0.82, 0.52 - 1.40, z0), width=1.18, height=1.74)
        add_cafe_serving_window(b, (0.68, 0.52 - 1.40, z0 + 1.20), width=1.52, height=1.04, frame_sw="wood_mid")
        b.add_striped_canopy((0.68, 0.52 - 1.46, z0 + 2.06), width=1.80, depth=0.86, sw_a=th["awning"])
        b.add_arched_window((0.0, 0.52 - 1.18, z0 + 3.22), width=0.88, height=0.94, has_flowerbox=True, flower_sw=th["flower"])
        b.add_cafe_umbrella_set((-1.55, -1.68, z0), umbrella_sw=th["umbrella"], scale=0.88)
        b.add_cafe_umbrella_set(( 1.55, -1.68, z0), umbrella_sw="sky_pastel", scale=0.88)

    elif var == "C":
        # GRAND SAKURA ROSE LATTE PALACE — 2-Story Palace + Domed Latte Cup Pavilion + Dual Terrace!
        b.add_chibi_wing((0.0, 0.50, z0), (4.55, 2.84, 2.36), th["wall"], th["roof"], "mansard", "wood_mid")
        top = b.add_chibi_wing((0.0, 0.50, z0 + 2.32), (3.45, 2.40, 1.84), "cream_wall", th["roof"], "dome", "wood_mid")
        add_coffee_cup_crown(b, (0.0, 0.50, top - 0.14), scale=1.42, cup_sw=th["cup"])
        b.add_arched_door((0.0, 0.50 - 1.42, z0), width=1.18, height=1.74)
        for sx in (-1.42, 1.42):
            add_cafe_serving_window(b, (sx, 0.50 - 1.42, z0 + 1.18), width=1.24, height=0.98, frame_sw="wood_mid")
            b.add_striped_canopy((sx, 0.50 - 1.48, z0 + 2.04), width=1.46, depth=0.82, sw_a=th["awning"])
        for sx in (-0.88, 0.88):
            b.add_arched_window((sx, 0.50 - 1.20, z0 + 3.30), width=0.72, height=0.90, has_shutters=True, shutter_sw=th["shutter"])
        b.add_cafe_umbrella_set((-1.58, -1.68, z0), umbrella_sw="sakura_deep", scale=0.88)
        b.add_cafe_umbrella_set(( 1.58, -1.68, z0), umbrella_sw="sakura_pink", scale=0.88)
        for sx in (-2.28, 2.28):
            b.add_flower_tuft((sx, -1.05, z0), scale=1.35, flower_sw=th["flower"], num_blooms=5)

    else:  # var == "D"
        # GRAND COPPER ROASTERY MANSION — 2-Story Espresso Roastery + Giant Moka Tower + Flue!
        b.add_chibi_wing((-0.46, 0.50, z0), (3.75, 2.85, 2.36), th["wall"], th["roof"], "mansard", "wood_dark")
        top = b.add_chibi_wing((-0.46, 0.50, z0 + 2.32), (3.15, 2.40, 1.88), "butter_wall", th["roof"], "gable", "wood_dark")
        add_moka_pot_crown(b, (-0.46, 0.50, top - 0.06), scale=1.38, body_sw="copper_warm")
        b.add_arched_door((-1.28, 0.50 - 1.42, z0), width=1.18, height=1.74)
        add_cafe_serving_window(b, (0.32, 0.50 - 1.42, z0 + 1.20), width=1.68, height=1.06)
        b.add_striped_canopy((0.32, 0.50 - 1.48, z0 + 2.08), width=1.96, depth=0.88, sw_a="roof_caramel")
        for sx in (-1.18, 0.22):
            b.add_arched_window((sx, 0.50 - 1.20, z0 + 3.32), width=0.68, height=0.88, has_shutters=True, shutter_sw="roof_sage")
        b.add_chimney((1.92, 0.50, z0 + 2.35), width=0.74, height=4.65, brick_sw="copper_warm", cap_sw="iron_dark", has_smoke_puff=True)
        b.add_rounded_box((0.92, 0.92, 0.56), loc=(1.92, 0.50, z0 + 0.28), bevel=0.07, swatch="stone_mid")
        for cz in (1.75, 3.25):
            b.add_rounded_box((0.82, 0.82, 0.14), loc=(1.92, 0.50, z0 + cz), bevel=0.03, swatch="iron_dark")
        b.add_cafe_umbrella_set((-1.58, -1.68, z0), umbrella_sw=th["umbrella"], scale=0.88)
        b.add_cafe_umbrella_set(( 1.52, -1.68, z0), umbrella_sw="roof_peach", scale=0.88)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Pilot 2: Building 16 B_CornerCafe Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_cafe_lv1, 2: build_cafe_lv2, 3: build_cafe_lv3, 4: build_cafe_lv4}
    grid_objs = {}
    all_objs = []
    max_dx, max_dy = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = builders[lv](var)
            info = audit_mesh_object(obj, max_width=5.96, max_depth=5.96)
            max_dx = max(max_dx, info["dx"])
            max_dy = max(max_dy, info["dy"])
            export_pack2_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 B_CornerCafe verified <= 6x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_CornerCafe.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_CornerCafe_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.25 if lv == 1 else (-2.48 if lv <= 3 else -2.62),
        dist_fn=lambda lv: 12.8 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 1.95 + (lv - 1) * 0.48,
    )
    print(f"[Done] 16 B_CornerCafe Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
