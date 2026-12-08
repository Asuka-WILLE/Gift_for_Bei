"""
Art_Pack2 Batch 1 Building 4 — B_DairyRanch Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 8.0m x 8.0m (4x4 primary 2m grid cells; geometry strictly centered <= 7.96m x 7.96m)
  - Scale: Calibrated for 1.0m Tuanzi Cowboy Ranchers (doorway ~1.64 - 1.76m)
  - Signature silhouette: Adorable pastel dairy barn crowned with a GIANT MILK BOTTLE / MILK CHURN sign,
    round dairy feed silo, ranch windmill, white paddock rail fencing, golden hay bales,
    wooden water trough, gleaming silver milk cans & cute chibi cow-spot accents!
  - Progression:
      Lv1: Cozy milking shelter + fenced hay paddock + water trough + milk cans (~3.8 - 4.4m)
      Lv2: Classic dairy barn + giant milk bottle rooftop sign + side hayloft + paddock (~4.8 - 5.5m)
      Lv3: Expanded creamery ranch + round dairy feed silo / ranch windmill + glowing parlour windows (~5.9 - 6.7m)
      Lv4: Grand Fairytale Dairy Estate + 2-story barn mansion + twin silo/windmill + glowing lanterns (~7.0 - 7.9m)
  - Variants A / B / C / D:
      A: Classic Red & White Dairy Barn (mushroom_red barn + white X-doors + giant milk bottle + red silo)
      B: Cow-Spot Sky Creamery (white_clean barn + sky_pastel roof + giant milk churn + cow-spot patches!)
      C: Mint Meadow Windmill Ranch (mint wall + sage roof + tall wooden farm windmill + watering trough)
      D: Peach Butter & Cheese Homestead (peach wall + warm caramel roof + cheese wheel stand + double loft)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_dairy_ranch.py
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
    "A": {"wall": "mushroom_red", "roof": "roof_caramel", "trim": "white_clean", "accent": "sky_pastel",  "cap": "awning_red"},
    "B": {"wall": "white_clean",  "roof": "sky_pastel",   "trim": "roof_slate",  "accent": "sky_pastel",  "cap": "postman_blue"},
    "C": {"wall": "wall_mint",    "roof": "roof_sage",    "trim": "white_clean", "accent": "candy_mint",  "cap": "roof_sage"},
    "D": {"wall": "wall_peach",   "roof": "roof_peach",   "trim": "wood_mid",    "accent": "wheat_gold",  "cap": "maple_orange"},
}


def add_giant_milk_bottle(b, loc, scale=1.0, cap_sw="sky_pastel", band_sw="postman_blue"):
    """Iconic giant chibi glass milk bottle crowning the Dairy Ranch roof!"""
    x, y, z = loc
    s = scale
    prof = [
        (0.0,       0.0),
        (0.42 * s,  0.0),
        (0.45 * s,  0.10 * s),
        (0.44 * s,  0.76 * s),
        (0.32 * s,  1.02 * s),
        (0.24 * s,  1.24 * s),
        (0.28 * s,  1.32 * s),
        (0.0,       1.34 * s),
    ]
    b.add_lathe(prof, segs=22, loc=(x, y, z), swatch="white_clean")
    # Colorful label stripe & bottle cap
    b.add_cylinder(0.455 * s, 0.455 * s, 0.28 * s, segs=22, loc=(x, y, z + 0.46 * s), bevel_caps=0.02, swatch=band_sw)
    b.add_cylinder(0.27 * s, 0.27 * s, 0.14 * s, segs=18, loc=(x, y, z + 1.38 * s), bevel_caps=0.03, swatch=cap_sw)
    # Cute cow-spot decal spheres on white bottle belly
    b.add_sphere((0.12 * s, 0.06 * s, 0.10 * s), loc=(x - 0.14 * s, y - 0.42 * s, z + 0.82 * s), u_segs=8, v_segs=6, swatch="iron_dark")
    b.add_sphere((0.09 * s, 0.06 * s, 0.08 * s), loc=(x + 0.18 * s, y - 0.40 * s, z + 0.24 * s), u_segs=8, v_segs=6, swatch="iron_dark")


def add_milk_churn_crown(b, loc, scale=1.0, trim_sw="sky_pastel"):
    """Iconic gleaming silver dairy milk churn sculpture for Var B!"""
    x, y, z = loc
    s = scale
    prof = [
        (0.0, 0.0), (0.48 * s, 0.0), (0.50 * s, 0.72 * s),
        (0.32 * s, 1.02 * s), (0.36 * s, 1.18 * s), (0.0, 1.24 * s),
    ]
    b.add_lathe(prof, segs=22, loc=(x, y, z), swatch="metal_soft")
    b.add_torus(0.49 * s, 0.045 * s, major_segs=20, minor_segs=6, loc=(x, y, z + 0.46 * s), swatch=trim_sw)
    b.add_cylinder(0.32 * s, 0.22 * s, 0.18 * s, segs=18, loc=(x, y, z + 1.30 * s), bevel_caps=0.03, swatch=trim_sw)
    for side in (-1.0, 1.0):
        b.add_torus(0.14 * s, 0.04 * s, major_segs=14, minor_segs=6, loc=(x + side * 0.44 * s, y, z + 0.86 * s),
                    rot_deg=(90, 0, 0), swatch="white_clean")


def add_ranch_windmill(b, loc, height=4.40, rot_z_deg=15.0, accent_sw="awning_red"):
    """Charming pastel farm water-pump windmill tower with multi-blade wheel!"""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    for sx in (-0.52, 0.52):
        for sy in (-0.52, 0.52):
            b.add_capsule(wpos((sx, sy, 0.0)), wpos((sx * 0.28, sy * 0.28, height)), 0.075, 0.055, segs=8, swatch="wood_mid")
    for hz in (height * 0.34, height * 0.68):
        s = 1.0 - (hz / height) * 0.66
        b.add_rounded_box((1.05 * s, 1.05 * s, 0.09), loc=wpos((0, 0, hz)), rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch="wood_dark")
    # Hub + 8 pastel windmill blades facing -Y
    b.add_cylinder(0.20, 0.20, 0.48, segs=12, loc=wpos((0, -0.05, height)), rot_deg=(90, 0, rot_z_deg), swatch="iron_dark")
    for i in range(8):
        a = i * 45.0
        rad = math.radians(a)
        bx, bz = math.cos(rad) * 0.68, math.sin(rad) * 0.68
        b.add_rounded_box((0.24, 0.06, 0.88), loc=wpos((bx, -0.32, height + bz)),
                          rot_deg=(0, a + 90, rot_z_deg), bevel=0.02,
                          swatch="white_clean" if i % 2 == 0 else accent_sw)


def add_dairy_silo(b, loc, radius=0.98, height=3.85, dome_sw="mushroom_red"):
    """Classic round cream dairy feed silo with red/pastel dome cap."""
    x, y, z = loc
    b.add_cylinder(radius * 1.05, radius * 1.02, 0.32, segs=20, loc=(x, y, z + 0.16), bevel_caps=0.05, swatch="stone_light")
    b.add_cylinder(radius, radius * 0.98, height, segs=20, loc=(x, y, z + 0.28 + height * 0.5), bevel_caps=0.04, swatch="cream_wall")
    for frac in (0.28, 0.58, 0.86):
        b.add_torus(radius * 1.00, 0.042, major_segs=20, minor_segs=6, loc=(x, y, z + 0.28 + height * frac), swatch="metal_soft")
    top_z = z + 0.28 + height
    prof = [(0, top_z), (radius * 1.06, top_z), (radius * 1.04, top_z + 0.28),
            (radius * 0.72, top_z + 0.78), (0, top_z + 1.02)]
    b.add_lathe(prof, segs=20, loc=(x, y, 0), swatch=dome_sw)
    b.add_sphere(0.14, loc=(x, y, top_z + 1.08), u_segs=10, v_segs=8, swatch="gold_bell")


def add_milk_cans_and_trough(b, loc, has_trough=True, accent_sw="sky_pastel"):
    """Gleaming silver milk churn cans + wooden ranch watering trough."""
    x, y, z = loc
    for ox, oy, s in ((0.0, 0.0, 1.0), (0.46, -0.14, 0.86), (-0.42, -0.16, 0.82)):
        b.add_cylinder(0.16 * s, 0.15 * s, 0.44 * s, segs=14, loc=(x + ox, y + oy, z + 0.22 * s),
                       bevel_caps=0.025, swatch="metal_soft")
        b.add_cylinder(0.11 * s, 0.13 * s, 0.16 * s, segs=12, loc=(x + ox, y + oy, z + 0.48 * s),
                       bevel_caps=0.02, swatch=accent_sw)
    if has_trough:
        tx, ty = x + 1.45, y + 0.10
        b.add_rounded_box((1.28, 0.62, 0.46), loc=(tx, ty, z + 0.23), bevel=0.05, swatch="wood_mid")
        b.add_rounded_box((1.08, 0.44, 0.10), loc=(tx, ty, z + 0.44), bevel=0.02, swatch="water_clear")


def add_hay_bales_and_paddock(b, x0, y0, width, depth, z0=0.12, fence_sw="white_clean"):
    """Open fenced meadow paddock with plump golden hay rolls & grassy pasture!"""
    hw, hd = width * 0.5, depth * 0.5
    # 3 sides + front side wings leaving wide open gate in center
    b.add_picket_fence((x0 - hw, y0 + hd, z0), (x0 + hw, y0 + hd, z0), height=0.72, spacing=0.55, swatch=fence_sw, rail_sw=fence_sw)
    b.add_picket_fence((x0 - hw, y0 - hd, z0), (x0 - hw, y0 + hd, z0), height=0.72, spacing=0.55, swatch=fence_sw, rail_sw=fence_sw)
    b.add_picket_fence((x0 + hw, y0 - hd, z0), (x0 + hw, y0 + hd, z0), height=0.72, spacing=0.55, swatch=fence_sw, rail_sw=fence_sw)
    b.add_picket_fence((x0 - hw, y0 - hd, z0), (x0 - 0.85, y0 - hd, z0), height=0.72, spacing=0.50, swatch=fence_sw, rail_sw=fence_sw)
    b.add_picket_fence((x0 + 0.85, y0 - hd, z0), (x0 + hw, y0 - hd, z0), height=0.72, spacing=0.50, swatch=fence_sw, rail_sw=fence_sw)

    # Golden hay rolls inside paddock
    b.add_cylinder(0.42, 0.42, 0.88, segs=14, loc=(x0 - hw * 0.48, y0 + hd * 0.15, z0 + 0.42),
                   rot_deg=(0, 90, 18), bevel_caps=0.06, swatch="wheat_gold")
    b.add_cylinder(0.38, 0.38, 0.82, segs=14, loc=(x0 - hw * 0.25, y0 - hd * 0.20, z0 + 0.38),
                   rot_deg=(0, 90, -24), bevel_caps=0.06, swatch="straw_hat")


def add_barn_x_door(b, loc, width=1.64, height=1.70, trim_sw="white_clean"):
    """Iconic double barn door with crisp white X-cross frame."""
    x, y, z = loc
    b.add_rounded_box((width + 0.16, 0.22, height + 0.10), loc=(x, y, z + height * 0.5 + 0.02), bevel=0.04, swatch=trim_sw)
    b.add_rounded_box((width, 0.14, height), loc=(x, y - 0.06, z + height * 0.5), bevel=0.03, swatch="wood_dark")
    b.add_capsule((x - width * 0.42, y - 0.14, z + 0.16), (x + width * 0.42, y - 0.14, z + height - 0.16), 0.048, 0.048, segs=6, swatch=trim_sw)
    b.add_capsule((x + width * 0.42, y - 0.14, z + 0.16), (x - width * 0.42, y - 0.14, z + height - 0.16), 0.048, 0.048, segs=6, swatch=trim_sw)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR DAIRY RANCH (8x8m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_ranch_lv1(var):
    b = Pack2Builder(f"B_DairyRanch_Lv1_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 4, 1, terrace_sw="stone_warm", has_steps=False)

    if var == "A":
        top = b.add_chibi_wing((0.0, 1.65, z0), (4.15, 2.55, 2.25), th["wall"], th["roof"], "gable", th["trim"])
        add_barn_x_door(b, (-0.55, 1.65 - 1.28, z0), width=1.56, height=1.64, trim_sw=th["trim"])
        b.add_round_window((1.22, 1.65 - 1.28, z0 + 1.32), radius=0.32, frame_sw=th["trim"])
        add_giant_milk_bottle(b, (0.0, 1.65, top - 0.10), scale=0.88, cap_sw=th["cap"], band_sw=th["accent"])
        add_hay_bales_and_paddock(b, 0.0, -1.45, 6.25, 2.75, z0=z0)
        add_milk_cans_and_trough(b, (0.55, -1.55, z0), has_trough=True, accent_sw=th["accent"])

    elif var == "B":
        top = b.add_chibi_wing((0.0, 1.65, z0), (4.05, 2.55, 2.25), th["wall"], th["roof"], "mansard", th["trim"])
        add_milk_churn_crown(b, (0.0, 1.65, top - 0.08), scale=0.92, trim_sw=th["cap"])
        add_barn_x_door(b, (-0.65, 1.65 - 1.28, z0), width=1.52, height=1.64, trim_sw=th["trim"])
        b.add_tall_shop_window((1.15, 1.65 - 1.28, z0 + 1.18), width=1.18, height=0.98, frame_sw=th["trim"])
        add_hay_bales_and_paddock(b, 0.0, -1.45, 6.25, 2.75, z0=z0)
        add_milk_cans_and_trough(b, (0.55, -1.55, z0), has_trough=True, accent_sw=th["cap"])

    elif var == "C":
        top = b.add_chibi_wing((-0.65, 1.65, z0), (3.85, 2.55, 2.22), th["wall"], th["roof"], "gable", th["trim"])
        add_ranch_windmill(b, (2.35, 1.65, z0), height=3.65, accent_sw=th["accent"])
        add_barn_x_door(b, (-0.65, 1.65 - 1.28, z0), width=1.54, height=1.64, trim_sw=th["trim"])
        add_hay_bales_and_paddock(b, 0.0, -1.45, 6.25, 2.75, z0=z0)
        add_milk_cans_and_trough(b, (0.55, -1.55, z0), has_trough=True, accent_sw=th["accent"])

    else:  # var == "D"
        top = b.add_chibi_wing((0.0, 1.65, z0), (4.15, 2.55, 2.25), th["wall"], th["roof"], "hip", th["trim"])
        add_giant_milk_bottle(b, (0.0, 1.65, top - 0.12), scale=0.86, cap_sw=th["cap"], band_sw=th["accent"])
        add_barn_x_door(b, (0.65, 1.65 - 1.28, z0), width=1.52, height=1.64, trim_sw="white_clean")
        b.add_tall_shop_window((-1.15, 1.65 - 1.28, z0 + 1.16), width=1.22, height=0.96, frame_sw=th["trim"])
        b.add_striped_canopy((-1.15, 1.65 - 1.34, z0 + 1.96), width=1.50, depth=0.76, sw_a=th["cap"])
        add_hay_bales_and_paddock(b, 0.0, -1.45, 6.25, 2.75, z0=z0, fence_sw="wood_light")
        add_milk_cans_and_trough(b, (0.55, -1.55, z0), has_trough=True, accent_sw=th["accent"])

    return b.build_object(ground_to_zero=True)


def build_ranch_lv2(var):
    b = Pack2Builder(f"B_DairyRanch_Lv2_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 4, 2, terrace_sw="stone_warm")

    if var == "A":
        top = b.add_chibi_wing((-0.65, 1.65, z0), (4.25, 2.68, 2.40), th["wall"], th["roof"], "gable", th["trim"])
        add_dairy_silo(b, (2.35, 1.68, z0), radius=0.92, height=3.45, dome_sw=th["wall"])
        add_giant_milk_bottle(b, (-0.65, 1.65, top - 0.08), scale=1.02, cap_sw=th["cap"], band_sw=th["accent"])
        add_barn_x_door(b, (-1.15, 1.65 - 1.34, z0), width=1.62, height=1.68, trim_sw=th["trim"])
        b.add_arched_window((0.68, 1.65 - 1.34, z0 + 1.25), width=0.82, height=0.94, frame_sw=th["trim"])
        add_hay_bales_and_paddock(b, 0.0, -1.48, 6.45, 2.85, z0=z0)
        add_milk_cans_and_trough(b, (0.55, -1.58, z0), has_trough=True, accent_sw=th["accent"])

    elif var == "B":
        top = b.add_chibi_wing((-0.62, 1.65, z0), (4.25, 2.68, 2.40), th["wall"], th["roof"], "mansard", th["trim"])
        add_dairy_silo(b, (2.35, 1.68, z0), radius=0.92, height=3.45, dome_sw=th["roof"])
        add_milk_churn_crown(b, (-0.62, 1.65, top - 0.08), scale=1.06, trim_sw=th["cap"])
        add_barn_x_door(b, (-1.15, 1.65 - 1.34, z0), width=1.60, height=1.68, trim_sw=th["trim"])
        b.add_tall_shop_window((0.68, 1.65 - 1.34, z0 + 1.18), width=1.35, height=1.02, frame_sw=th["trim"])
        add_hay_bales_and_paddock(b, 0.0, -1.48, 6.45, 2.85, z0=z0)
        add_milk_cans_and_trough(b, (0.55, -1.58, z0), has_trough=True, accent_sw=th["cap"])

    elif var == "C":
        top = b.add_chibi_wing((-0.65, 1.65, z0), (4.25, 2.68, 2.40), th["wall"], th["roof"], "gable", th["trim"])
        add_ranch_windmill(b, (2.38, 1.65, z0), height=4.25, accent_sw=th["accent"])
        add_giant_milk_bottle(b, (-0.65, 1.65, top - 0.10), scale=0.98, cap_sw=th["cap"], band_sw=th["accent"])
        add_barn_x_door(b, (-1.15, 1.65 - 1.34, z0), width=1.60, height=1.68, trim_sw=th["trim"])
        b.add_arched_window((0.68, 1.65 - 1.34, z0 + 1.25), width=0.82, height=0.94, frame_sw=th["trim"])
        add_hay_bales_and_paddock(b, 0.0, -1.48, 6.45, 2.85, z0=z0)
        add_milk_cans_and_trough(b, (0.55, -1.58, z0), has_trough=True, accent_sw=th["accent"])

    else:  # var == "D"
        top = b.add_chibi_wing((0.65, 1.65, z0), (4.25, 2.68, 2.40), th["wall"], th["roof"], "hip", th["trim"])
        add_dairy_silo(b, (-2.35, 1.68, z0), radius=0.92, height=3.45, dome_sw=th["roof"])
        add_giant_milk_bottle(b, (0.65, 1.65, top - 0.10), scale=1.0, cap_sw=th["cap"], band_sw=th["accent"])
        add_barn_x_door(b, (1.15, 1.65 - 1.34, z0), width=1.60, height=1.68, trim_sw="white_clean")
        b.add_tall_shop_window((-0.68, 1.65 - 1.34, z0 + 1.18), width=1.35, height=1.02, frame_sw=th["trim"])
        b.add_striped_canopy((-0.68, 1.65 - 1.40, z0 + 2.02), width=1.62, depth=0.80, sw_a=th["cap"])
        add_hay_bales_and_paddock(b, 0.0, -1.48, 6.45, 2.85, z0=z0, fence_sw="wood_light")
        add_milk_cans_and_trough(b, (0.55, -1.58, z0), has_trough=True, accent_sw=th["accent"])

    return b.build_object(ground_to_zero=True)


def build_ranch_lv3(var):
    b = Pack2Builder(f"B_DairyRanch_Lv3_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 4, 3, terrace_sw="stone_warm")

    if var == "A":
        b.add_chibi_wing((-0.68, 1.68, z0), (4.45, 2.75, 2.28), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((-0.68, 1.68, z0 + 2.24), (3.55, 2.32, 1.72), th["wall"], th["roof"], "gable", th["trim"])
        add_dairy_silo(b, (2.42, 1.68, z0), radius=0.98, height=4.45, dome_sw=th["wall"])
        add_giant_milk_bottle(b, (-0.68, 1.68, top - 0.08), scale=1.20, cap_sw=th["cap"], band_sw=th["accent"])
        add_barn_x_door(b, (-1.22, 1.68 - 1.38, z0), width=1.66, height=1.70, trim_sw=th["trim"])
        b.add_tall_shop_window((0.72, 1.68 - 1.38, z0 + 1.20), width=1.42, height=1.04, frame_sw=th["trim"])
        for sx in (-1.52, 0.16):
            b.add_arched_window((sx, 1.68 - 1.16, z0 + 3.10), width=0.72, height=0.88, frame_sw=th["trim"])
        add_hay_bales_and_paddock(b, 0.0, -1.52, 6.55, 2.85, z0=z0)
        add_milk_cans_and_trough(b, (0.55, -1.62, z0), has_trough=True, accent_sw=th["accent"])

    elif var == "B":
        b.add_chibi_wing((-0.68, 1.68, z0), (4.45, 2.75, 2.28), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((-0.68, 1.68, z0 + 2.24), (3.45, 2.30, 1.72), th["wall"], th["roof"], "mansard", th["trim"])
        add_dairy_silo(b, (2.42, 1.68, z0), radius=0.98, height=4.45, dome_sw=th["roof"])
        add_milk_churn_crown(b, (-0.68, 1.68, top - 0.06), scale=1.24, trim_sw=th["cap"])
        add_barn_x_door(b, (-1.22, 1.68 - 1.38, z0), width=1.66, height=1.70, trim_sw=th["trim"])
        b.add_tall_shop_window((0.72, 1.68 - 1.38, z0 + 1.20), width=1.45, height=1.04, frame_sw=th["trim"])
        for sx in (-1.52, 0.16):
            b.add_round_window((sx, 1.68 - 1.15, z0 + 3.12), radius=0.34, frame_sw=th["trim"])
        add_hay_bales_and_paddock(b, 0.0, -1.52, 6.55, 2.85, z0=z0)
        add_milk_cans_and_trough(b, (0.55, -1.62, z0), has_trough=True, accent_sw=th["cap"])

    elif var == "C":
        b.add_chibi_wing((-0.68, 1.68, z0), (4.45, 2.75, 2.28), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((-0.68, 1.68, z0 + 2.24), (3.55, 2.32, 1.72), "cream_wall", th["roof"], "gable", th["trim"])
        add_ranch_windmill(b, (2.42, 1.68, z0), height=5.10, accent_sw=th["accent"])
        add_giant_milk_bottle(b, (-0.68, 1.68, top - 0.08), scale=1.18, cap_sw=th["cap"], band_sw=th["accent"])
        add_barn_x_door(b, (-1.22, 1.68 - 1.38, z0), width=1.66, height=1.70, trim_sw=th["trim"])
        b.add_tall_shop_window((0.72, 1.68 - 1.38, z0 + 1.20), width=1.42, height=1.04, frame_sw=th["trim"])
        for sx in (-1.52, 0.16):
            b.add_arched_window((sx, 1.68 - 1.16, z0 + 3.10), width=0.72, height=0.88, has_flowerbox=True, flower_sw="tulip_yellow")
        add_hay_bales_and_paddock(b, 0.0, -1.52, 6.55, 2.85, z0=z0)
        add_milk_cans_and_trough(b, (0.55, -1.62, z0), has_trough=True, accent_sw=th["accent"])

    else:  # var == "D"
        b.add_chibi_wing((0.68, 1.68, z0), (4.45, 2.75, 2.28), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((0.68, 1.68, z0 + 2.24), (3.55, 2.32, 1.72), "butter_wall", th["roof"], "hip", th["trim"])
        add_dairy_silo(b, (-2.42, 1.68, z0), radius=0.98, height=4.45, dome_sw=th["roof"])
        add_giant_milk_bottle(b, (0.68, 1.68, top - 0.10), scale=1.18, cap_sw=th["cap"], band_sw=th["accent"])
        add_barn_x_door(b, (1.22, 1.68 - 1.38, z0), width=1.66, height=1.70, trim_sw="white_clean")
        b.add_tall_shop_window((-0.72, 1.68 - 1.38, z0 + 1.20), width=1.42, height=1.04, frame_sw=th["trim"])
        b.add_striped_canopy((-0.72, 1.68 - 1.44, z0 + 2.04), width=1.72, depth=0.82, sw_a=th["cap"])
        for sx in (-0.16, 1.52):
            b.add_arched_window((sx, 1.68 - 1.16, z0 + 3.10), width=0.72, height=0.88, has_shutters=True, shutter_sw="roof_sage")
        add_hay_bales_and_paddock(b, 0.0, -1.52, 6.55, 2.85, z0=z0, fence_sw="wood_light")
        add_milk_cans_and_trough(b, (0.55, -1.62, z0), has_trough=True, accent_sw=th["accent"])

    return b.build_object(ground_to_zero=True)


def build_ranch_lv4(var):
    b = Pack2Builder(f"B_DairyRanch_Lv4_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 4, 4, terrace_sw="stone_warm")

    if var == "A":
        # GRAND RED DAIRY ESTATE — 2-Story Barn + Silo + Ranch Windmill + Giant Milk Bottle!
        b.add_chibi_wing((0.0, 1.68, z0), (4.05, 2.82, 2.38), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((0.0, 1.68, z0 + 2.34), (3.25, 2.36, 1.88), th["wall"], th["roof"], "gable", th["trim"])
        add_giant_milk_bottle(b, (0.0, 1.68, top - 0.08), scale=1.36, cap_sw=th["cap"], band_sw=th["accent"])
        add_dairy_silo(b, (2.68, 1.68, z0), radius=0.92, height=4.85, dome_sw=th["wall"])
        add_ranch_windmill(b, (-2.68, 1.68, z0), height=5.35, rot_z_deg=-15, accent_sw=th["cap"])
        add_barn_x_door(b, (0.0, 1.68 - 1.40, z0), width=1.74, height=1.74, trim_sw=th["trim"])
        for sx in (-1.35, 1.35):
            b.add_round_window((sx, 1.68 - 1.40, z0 + 1.35), radius=0.30, frame_sw=th["trim"])
        for sx in (-0.88, 0.88):
            b.add_arched_window((sx, 1.68 - 1.18, z0 + 3.30), width=0.72, height=0.90, frame_sw=th["trim"])
        add_hay_bales_and_paddock(b, 0.0, -1.55, 6.65, 2.82, z0=z0)
        add_milk_cans_and_trough(b, (0.55, -1.65, z0), has_trough=True, accent_sw=th["accent"])

    elif var == "B":
        # GRAND COW-SPOT CREAMERY — Twin Sky-Domed Silos + Giant Milk Churn + Glowing Tasting Room!
        b.add_chibi_wing((0.0, 1.68, z0), (4.05, 2.82, 2.38), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((0.0, 1.68, z0 + 2.34), (3.25, 2.36, 1.88), th["wall"], th["roof"], "mansard", th["trim"])
        add_milk_churn_crown(b, (0.0, 1.68, top - 0.06), scale=1.38, trim_sw=th["cap"])
        for side in (-1.0, 1.0):
            add_dairy_silo(b, (side * 2.68, 1.68, z0), radius=0.90, height=4.75, dome_sw=th["roof"])
            b.add_round_window((side * 0.88, 1.68 - 1.18, z0 + 3.30), radius=0.34, frame_sw=th["trim"])
        add_barn_x_door(b, (-0.75, 1.68 - 1.40, z0), width=1.64, height=1.74, trim_sw=th["trim"])
        b.add_tall_shop_window((1.05, 1.68 - 1.40, z0 + 1.22), width=1.32, height=1.08, frame_sw=th["trim"])
        add_hay_bales_and_paddock(b, 0.0, -1.55, 6.65, 2.82, z0=z0)
        add_milk_cans_and_trough(b, (0.55, -1.65, z0), has_trough=True, accent_sw=th["cap"])

    elif var == "C":
        # GRAND MINT WINDMILL RANCH — Twin Windmills + 2-Story Mint Dairy Hall!
        b.add_chibi_wing((0.0, 1.68, z0), (4.05, 2.82, 2.38), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((0.0, 1.68, z0 + 2.34), (3.25, 2.36, 1.88), "cream_wall", th["roof"], "gable", th["trim"])
        add_giant_milk_bottle(b, (0.0, 1.68, top - 0.08), scale=1.32, cap_sw=th["cap"], band_sw=th["accent"])
        add_ranch_windmill(b, (2.68, 1.68, z0), height=5.55, rot_z_deg=14, accent_sw=th["accent"])
        add_ranch_windmill(b, (-2.68, 1.68, z0), height=4.75, rot_z_deg=-18, accent_sw="wheat_gold")
        add_barn_x_door(b, (0.0, 1.68 - 1.40, z0), width=1.74, height=1.74, trim_sw=th["trim"])
        for sx in (-0.88, 0.88):
            b.add_arched_window((sx, 1.68 - 1.18, z0 + 3.30), width=0.72, height=0.90, has_flowerbox=True, flower_sw="tulip_yellow")
        add_hay_bales_and_paddock(b, 0.0, -1.55, 6.65, 2.82, z0=z0)
        add_milk_cans_and_trough(b, (0.55, -1.65, z0), has_trough=True, accent_sw=th["accent"])

    else:  # var == "D"
        # GRAND PEACH CREAMERY HOMESTEAD — 2-Story Homestead + Silo + Twin Awnings + Chimney!
        b.add_chibi_wing((0.68, 1.68, z0), (4.65, 2.82, 2.38), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((0.68, 1.68, z0 + 2.34), (3.75, 2.36, 1.88), "butter_wall", th["roof"], "hip", th["trim"])
        add_dairy_silo(b, (-2.52, 1.68, z0), radius=0.98, height=4.85, dome_sw=th["roof"])
        add_giant_milk_bottle(b, (0.68, 1.68, top - 0.10), scale=1.34, cap_sw=th["cap"], band_sw=th["accent"])
        add_barn_x_door(b, (1.25, 1.68 - 1.40, z0), width=1.72, height=1.74, trim_sw="white_clean")
        b.add_tall_shop_window((-0.78, 1.68 - 1.40, z0 + 1.22), width=1.48, height=1.08, frame_sw=th["trim"])
        b.add_striped_canopy((-0.78, 1.68 - 1.46, z0 + 2.10), width=1.78, depth=0.84, sw_a=th["cap"])
        for sx in (-0.18, 1.56):
            b.add_arched_window((sx, 1.68 - 1.18, z0 + 3.30), width=0.74, height=0.90, has_shutters=True, shutter_sw="roof_sage")
        b.add_chimney((2.42, 2.35, top - 0.12), width=0.54, height=1.42, has_smoke_puff=True)
        add_hay_bales_and_paddock(b, 0.0, -1.55, 6.65, 2.82, z0=z0, fence_sw="wood_light")
        add_milk_cans_and_trough(b, (0.55, -1.65, z0), has_trough=True, accent_sw=th["accent"])

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 1.4: Building 16 B_DairyRanch Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_ranch_lv1, 2: build_ranch_lv2, 3: build_ranch_lv3, 4: build_ranch_lv4}
    grid_objs = {}
    all_objs = []
    max_dx, max_dy = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = builders[lv](var)
            info = audit_mesh_object(obj, max_width=7.96, max_depth=7.96)
            max_dx = max(max_dx, info["dx"])
            max_dy = max(max_dy, info["dy"])
            export_pack2_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 B_DairyRanch verified <= 8x8m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_DairyRanch.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_DairyRanch_16Matrix.png",
        tuanzi_y_fn=lambda lv: -3.28 if lv <= 2 else -3.55,
        dist_fn=lambda lv: 16.5 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 2.0 + (lv - 1) * 0.52,
    )
    print(f"[Done] 16 B_DairyRanch Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
