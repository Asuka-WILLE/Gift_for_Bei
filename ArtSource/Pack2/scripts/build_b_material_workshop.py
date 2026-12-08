"""
Art_Pack2 Batch 2 Building 1 — B_MaterialWorkshop Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 8.0m x 6.0m (4x3 primary 2m grid cells; geometry strictly centered <= 7.96m x 5.96m)
  - Scale: Calibrated for 1.0m Tuanzi Craft/Lumber Workers (doorway ~1.64 - 1.76m)
  - Signature silhouette: Giant circular sawblade emblem, glowing brick kiln oven with tall chimney,
    stacked freshly sawn timber planks & terracotta brick pallets, overhead timber gantry & work yard!
  - Progression:
      Lv1: Cozy joinery & brick-kiln workshop + plank & brick pallets + glowing kiln mouth (~3.9 - 4.4m)
      Lv2: Expanded workshop hall + rooftop circular sawblade sign + covered lumber rack + chimney (~4.7 - 5.3m)
      Lv3: Two-story materials mill + side brick kiln tower / grindstone wheel + glowing clerestory (~5.7 - 6.4m)
      Lv4: Grand Fairytale Building-Materials Factory + twin kiln chimneys + timber gantry + lanterns (~6.6 - 7.5m)
  - Variants A / B / C / D:
      A: Classic Caramel Sawmill & Brick Kiln (butter wall + caramel roof + giant sawblade + brick oven)
      B: Slate Masonry & Grindstone Mill (cream wall + slate roof + side stone grindstone wheel + stone pallets)
      C: Copper Foundry & Brickworks (peach wall + warm brick kiln tower + twin copper chimneys)
      D: Sage Clerestory Timber Works (mint wall + sage roof + covered plank canopy + timber gantry)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_material_workshop.py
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
    "A": {"wall": "butter_wall", "roof": "roof_caramel", "trim": "wood_dark", "accent": "brick_red",    "base": "brick_warm"},
    "B": {"wall": "cream_wall",  "roof": "roof_slate",   "trim": "wood_mid",  "accent": "sky_pastel",   "base": "stone_mid"},
    "C": {"wall": "wall_peach",  "roof": "roof_peach",   "trim": "wood_dark", "accent": "copper_warm",  "base": "brick_warm"},
    "D": {"wall": "wall_mint",   "roof": "roof_sage",    "trim": "wood_mid",  "accent": "wheat_gold",   "base": "stone_warm"},
}


def add_sawblade_emblem(b, loc, radius=0.52, rot_z_deg=0.0):
    """Chunky stylized metallic circular sawblade workshop sign facing -Y."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_cylinder(radius * 0.86, radius * 0.86, 0.10, segs=20, loc=loc,
                   rot_deg=(90, 0, rot_z_deg), bevel_caps=0.02, swatch="metal_soft")
    b.add_cylinder(radius * 0.28, radius * 0.28, 0.16, segs=12, loc=loc,
                   rot_deg=(90, 0, rot_z_deg), bevel_caps=0.02, swatch="copper_warm")
    for i in range(10):
        a = 2.0 * math.pi * i / 10.0
        tx, tz = math.cos(a) * radius * 0.94, math.sin(a) * radius * 0.94
        b.add_rounded_box((radius * 0.22, 0.09, radius * 0.22), loc=wpos((tx, 0, tz)),
                          rot_deg=(0, math.degrees(a) + 25, rot_z_deg), bevel=0.02, swatch="metal_soft")


def add_brick_kiln_tower(b, loc, radius=0.88, height=2.65, brick_sw="brick_warm"):
    """Chunky storybook brick-baking kiln with glowing ember hearth & smoky chimney."""
    x, y, z = loc
    b.add_cylinder(radius * 1.04, radius * 0.96, 1.35, segs=18, loc=(x, y, z + 0.68), bevel_caps=0.06, swatch=brick_sw)
    b.add_torus(radius * 0.98, 0.07, major_segs=18, minor_segs=6, loc=(x, y, z + 1.35), swatch="iron_dark")
    # Glowing brick kiln mouth facing -Y
    b.add_rounded_box((radius * 0.85, 0.24, 0.72), loc=(x, y - radius * 0.88, z + 0.56), bevel=0.06, swatch="stone_mid")
    b.add_rounded_box((radius * 0.62, 0.16, 0.52), loc=(x, y - radius * 0.94, z + 0.52), bevel=0.04, swatch="window_glow", mat_index=1)
    # Tapered chimney stack rising from kiln dome
    b.add_cylinder(radius * 0.78, radius * 0.38, height - 1.25, segs=16,
                   loc=(x, y, z + 1.35 + (height - 1.25) * 0.5), bevel_caps=0.04, swatch=brick_sw)
    top_z = z + height + 0.10
    b.add_cylinder(radius * 0.48, radius * 0.48, 0.18, segs=16, loc=(x, y, top_z), bevel_caps=0.03, swatch="stone_warm")
    b.add_sphere(0.18, loc=(x + 0.06, y, top_z + 0.34), u_segs=10, v_segs=8, swatch="white_clean")
    b.add_sphere(0.24, loc=(x + 0.18, y + 0.06, top_z + 0.64), u_segs=10, v_segs=8, swatch="white_clean")


def add_plank_and_brick_pallets(b, loc, rot_z_deg=0.0):
    """Neatly stacked freshly sawn golden wooden planks & terracotta bricks on yard pallets."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    # Sawn timber plank stack
    for r in range(3):
        for c in range(3):
            b.add_rounded_box((1.05, 0.18, 0.12), loc=wpos((-0.15, -0.22 + c * 0.22, 0.08 + r * 0.14)),
                              rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch="log_cut" if (r + c) % 2 == 0 else "wood_light")
    # Neat terracotta brick pallet beside planks
    for r in range(3):
        for c in range(2):
            b.add_rounded_box((0.42, 0.22, 0.16), loc=wpos((0.76, -0.14 + c * 0.26, 0.10 + r * 0.17)),
                              rot_deg=(0, 0, rot_z_deg + (4 if r == 1 else 0)), bevel=0.025,
                              swatch="brick_red" if (r + c) % 2 == 0 else "brick_warm")


def add_stone_millwheel(b, loc, radius=0.92, rot_z_deg=0.0):
    """Chunky stone-cutting/grinding wheel mounted on workshop flank for Var B."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((0.68, 1.85, 0.42), loc=wpos((0, 0, 0.21)), rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch="stone_mid")
    b.add_cylinder(radius, radius, 0.34, segs=20, loc=wpos((0, 0, radius + 0.28)),
                   rot_deg=(0, 90, rot_z_deg), bevel_caps=0.05, swatch="stone_light")
    b.add_cylinder(0.24, 0.24, 0.56, segs=12, loc=wpos((0, 0, radius + 0.28)),
                   rot_deg=(0, 90, rot_z_deg), bevel_caps=0.03, swatch="wood_dark")


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR MATERIAL WORKSHOP (8x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_material_lv1(var):
    b = Pack2Builder(f"B_MaterialWorkshop_Lv1_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 1, terrace_sw="stone_warm", has_steps=False)

    if var == "A":
        top = b.add_chibi_wing((-0.55, 0.42, z0), (4.25, 2.82, 2.20), th["wall"], th["roof"], "gable", th["trim"], th["base"])
        add_sawblade_emblem(b, (-0.55, 0.42 - 1.44, z0 + 2.65), radius=0.50)
        add_brick_kiln_tower(b, (2.35, 0.45, z0), radius=0.82, height=2.95)
        b.add_arched_door((-1.45, 0.42 - 1.40, z0), width=1.14, height=1.64)
        b.add_tall_shop_window((0.35, 0.42 - 1.40, z0 + 1.15), width=1.56, height=1.06, frame_sw=th["trim"])
        add_plank_and_brick_pallets(b, (-2.35, -1.55, z0), rot_z_deg=10)

    elif var == "B":
        top = b.add_chibi_wing((-0.45, 0.42, z0), (4.35, 2.82, 2.22), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        add_stone_millwheel(b, (2.25, 0.42, z0), radius=0.86)
        b.add_arched_door((-1.35, 0.42 - 1.40, z0), width=1.14, height=1.64)
        b.add_tall_shop_window((0.45, 0.42 - 1.40, z0 + 1.15), width=1.58, height=1.06, frame_sw=th["trim"])
        add_sawblade_emblem(b, (-0.45, 0.42 - 1.42, z0 + 2.70), radius=0.48)
        add_plank_and_brick_pallets(b, (-2.35, -1.55, z0), rot_z_deg=6)

    elif var == "C":
        top = b.add_chibi_wing((0.45, 0.42, z0), (4.25, 2.82, 2.22), th["wall"], th["roof"], "hip", th["trim"], th["base"])
        add_brick_kiln_tower(b, (-2.38, 0.45, z0), radius=0.84, height=3.10, brick_sw="brick_red")
        b.add_arched_door((1.35, 0.42 - 1.40, z0), width=1.14, height=1.64)
        b.add_tall_shop_window((-0.45, 0.42 - 1.40, z0 + 1.15), width=1.56, height=1.06, frame_sw=th["trim"])
        add_plank_and_brick_pallets(b, (2.05, -1.55, z0), rot_z_deg=-12)

    else:  # var == "D"
        top = b.add_chibi_wing((-0.55, 0.42, z0), (4.25, 2.82, 2.22), th["wall"], th["roof"], "gable", th["trim"], th["base"])
        # Side covered timber/brick shed wing
        for sy in (-0.75, 1.50):
            b.add_capsule((2.98, sy, z0), (2.98, sy, z0 + 1.90), 0.085, 0.075, segs=8, swatch=th["trim"])
        b.add_rounded_box((1.72, 2.55, 0.16), loc=(2.35, 0.38, z0 + 2.02), rot_deg=(0, 16, 0), bevel=0.04, swatch=th["roof"])
        add_plank_and_brick_pallets(b, (2.25, 0.35, z0), rot_z_deg=90)
        b.add_arched_door((-1.42, 0.42 - 1.40, z0), width=1.14, height=1.64)
        b.add_tall_shop_window((0.35, 0.42 - 1.40, z0 + 1.15), width=1.55, height=1.06, frame_sw=th["trim"])
        add_sawblade_emblem(b, (-0.55, 0.42 - 1.44, z0 + 2.65), radius=0.48)
        b.add_hanging_lantern((2.82, -0.75, z0 + 1.84), chain_len=0.16, glow_idx=1)

    return b.build_object(ground_to_zero=True)


def build_material_lv2(var):
    b = Pack2Builder(f"B_MaterialWorkshop_Lv2_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 2, terrace_sw="stone_warm")

    if var == "A":
        top = b.add_chibi_wing((-0.62, 0.45, z0), (4.55, 2.92, 2.40), th["wall"], th["roof"], "gable", th["trim"], th["base"])
        add_sawblade_emblem(b, (-0.62, 0.45 - 1.46, z0 + 2.95), radius=0.56)
        add_brick_kiln_tower(b, (2.48, 0.45, z0), radius=0.90, height=3.65)
        b.add_arched_door((-1.58, 0.45 - 1.46, z0), width=1.16, height=1.68)
        b.add_tall_shop_window((0.32, 0.45 - 1.46, z0 + 1.18), width=1.78, height=1.10, frame_sw=th["trim"])
        b.add_striped_canopy((0.32, 0.45 - 1.52, z0 + 2.04), width=2.08, depth=0.82, sw_a=th["accent"])
        add_plank_and_brick_pallets(b, (-2.42, -1.62, z0), rot_z_deg=10)

    elif var == "B":
        top = b.add_chibi_wing((-0.55, 0.45, z0), (4.55, 2.92, 2.40), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        add_stone_millwheel(b, (2.38, 0.45, z0), radius=0.98)
        add_sawblade_emblem(b, (-0.55, 0.45 - 1.46, z0 + 2.92), radius=0.54)
        b.add_arched_door((-1.52, 0.45 - 1.46, z0), width=1.16, height=1.68)
        b.add_tall_shop_window((0.38, 0.45 - 1.46, z0 + 1.18), width=1.78, height=1.10, frame_sw=th["trim"])
        add_plank_and_brick_pallets(b, (-2.42, -1.62, z0), rot_z_deg=8)
        b.add_chimney((-1.95, 1.25, top - 0.15), width=0.52, height=1.25, has_smoke_puff=True)

    elif var == "C":
        top = b.add_chibi_wing((0.55, 0.45, z0), (4.55, 2.92, 2.40), th["wall"], th["roof"], "hip", th["trim"], th["base"])
        add_brick_kiln_tower(b, (-2.48, 0.45, z0), radius=0.92, height=3.85, brick_sw="brick_red")
        b.add_arched_door((1.52, 0.45 - 1.46, z0), width=1.16, height=1.68)
        b.add_tall_shop_window((-0.38, 0.45 - 1.46, z0 + 1.18), width=1.78, height=1.10, frame_sw=th["trim"])
        b.add_striped_canopy((-0.38, 0.45 - 1.52, z0 + 2.04), width=2.08, depth=0.82, sw_a=th["accent"])
        add_plank_and_brick_pallets(b, (2.05, -1.62, z0), rot_z_deg=-10)

    else:  # var == "D"
        top = b.add_chibi_wing((-0.62, 0.45, z0), (4.55, 2.92, 2.40), th["wall"], th["roof"], "gable", th["trim"], th["base"])
        for sy in (-0.80, 1.60):
            b.add_capsule((3.08, sy, z0), (3.08, sy, z0 + 2.08), 0.09, 0.08, segs=8, swatch=th["trim"])
        b.add_rounded_box((1.82, 2.72, 0.18), loc=(2.42, 0.40, z0 + 2.22), rot_deg=(0, 16, 0), bevel=0.05, swatch=th["roof"])
        add_plank_and_brick_pallets(b, (2.32, 0.35, z0), rot_z_deg=90)
        b.add_arched_door((-1.58, 0.45 - 1.46, z0), width=1.16, height=1.68)
        b.add_tall_shop_window((0.32, 0.45 - 1.46, z0 + 1.18), width=1.76, height=1.10, frame_sw=th["trim"])
        add_sawblade_emblem(b, (-0.62, 0.45 - 1.46, z0 + 2.95), radius=0.54)
        b.add_hanging_lantern((2.92, -0.80, z0 + 2.02), chain_len=0.18, glow_idx=1)
        b.add_picket_fence((-3.15, -2.28, z0 - 0.10), (-1.45, -2.28, z0 - 0.10), height=0.58, swatch="wood_light")

    return b.build_object(ground_to_zero=True)


def build_material_lv3(var):
    b = Pack2Builder(f"B_MaterialWorkshop_Lv3_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 3, terrace_sw="stone_warm")

    if var == "A":
        b.add_chibi_wing((-0.65, 0.45, z0), (4.85, 3.00, 2.28), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((-0.65, 0.45, z0 + 2.24), (3.85, 2.48, 1.72), "cream_wall", th["roof"], "gable", th["trim"], th["base"])
        add_sawblade_emblem(b, (-0.65, 0.45 - 1.28, top - 0.20), radius=0.64)
        add_brick_kiln_tower(b, (2.62, 0.45, z0), radius=0.94, height=4.55)
        b.add_arched_door((-1.68, 0.45 - 1.50, z0), width=1.18, height=1.72)
        b.add_tall_shop_window((0.35, 0.45 - 1.50, z0 + 1.18), width=1.92, height=1.12, frame_sw=th["trim"])
        b.add_striped_canopy((0.35, 0.45 - 1.56, z0 + 2.04), width=2.24, depth=0.86, sw_a=th["accent"])
        for sx in (-1.58, 0.28):
            b.add_arched_window((sx, 0.45 - 1.24, z0 + 3.10), width=0.72, height=0.88, has_shutters=True, shutter_sw="roof_sage")
        add_plank_and_brick_pallets(b, (-2.52, -1.68, z0), rot_z_deg=8)

    elif var == "B":
        b.add_chibi_wing((-0.55, 0.45, z0), (4.85, 3.00, 2.28), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((-0.55, 0.45, z0 + 2.24), (3.85, 2.48, 1.72), "plaza_cream", th["roof"], "mansard", th["trim"], th["base"])
        add_stone_millwheel(b, (2.52, 0.45, z0), radius=1.08)
        add_sawblade_emblem(b, (-0.55, 0.45 - 1.26, z0 + 4.45), radius=0.62)
        b.add_arched_door((-1.58, 0.45 - 1.50, z0), width=1.18, height=1.72)
        b.add_tall_shop_window((0.42, 0.45 - 1.50, z0 + 1.18), width=1.92, height=1.12, frame_sw=th["trim"])
        for sx in (-1.48, 0.38):
            b.add_round_window((sx, 0.45 - 1.24, z0 + 3.12), radius=0.34)
        b.add_chimney((-2.02, 1.25, top - 0.15), width=0.56, height=1.45, has_smoke_puff=True)
        add_plank_and_brick_pallets(b, (-2.52, -1.68, z0), rot_z_deg=6)

    elif var == "C":
        b.add_chibi_wing((0.55, 0.45, z0), (4.85, 3.00, 2.28), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((0.55, 0.45, z0 + 2.24), (3.85, 2.48, 1.72), "cream_wall", th["roof"], "hip", th["trim"], th["base"])
        add_brick_kiln_tower(b, (-2.62, 0.45, z0), radius=0.95, height=4.75, brick_sw="brick_red")
        b.add_arched_door((1.58, 0.45 - 1.50, z0), width=1.18, height=1.72)
        b.add_tall_shop_window((-0.42, 0.45 - 1.50, z0 + 1.18), width=1.92, height=1.12, frame_sw=th["trim"])
        b.add_striped_canopy((-0.42, 0.45 - 1.56, z0 + 2.04), width=2.24, depth=0.86, sw_a=th["accent"])
        for sx in (-0.38, 1.48):
            b.add_arched_window((sx, 0.45 - 1.24, z0 + 3.10), width=0.72, height=0.88, has_shutters=True, shutter_sw=th["accent"])
        add_plank_and_brick_pallets(b, (2.15, -1.68, z0), rot_z_deg=-8)

    else:  # var == "D"
        b.add_chibi_wing((-0.65, 0.45, z0), (4.85, 3.00, 2.28), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((-0.65, 0.45, z0 + 2.24), (3.85, 2.48, 1.72), "cream_wall", th["roof"], "gable", th["trim"], th["base"])
        for sy in (-0.82, 1.65):
            b.add_capsule((3.15, sy, z0), (3.15, sy, z0 + 2.22), 0.095, 0.085, segs=8, swatch=th["trim"])
        b.add_rounded_box((1.88, 2.80, 0.18), loc=(2.48, 0.42, z0 + 2.36), rot_deg=(0, 16, 0), bevel=0.05, swatch=th["roof"])
        add_plank_and_brick_pallets(b, (2.38, 0.35, z0), rot_z_deg=90)
        b.add_arched_door((-1.68, 0.45 - 1.50, z0), width=1.18, height=1.72)
        b.add_tall_shop_window((0.35, 0.45 - 1.50, z0 + 1.18), width=1.92, height=1.12, frame_sw=th["trim"])
        add_sawblade_emblem(b, (-0.65, 0.45 - 1.28, top - 0.20), radius=0.62)
        for sx in (-1.58, 0.28):
            b.add_arched_window((sx, 0.45 - 1.24, z0 + 3.10), width=0.72, height=0.88, has_shutters=True, shutter_sw=th["accent"])
        b.add_hanging_lantern((2.98, -0.82, z0 + 2.15), chain_len=0.20, glow_idx=1)

    return b.build_object(ground_to_zero=True)


def build_material_lv4(var):
    b = Pack2Builder(f"B_MaterialWorkshop_Lv4_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 4, terrace_sw="stone_warm")

    if var == "A":
        # GRAND SAWMILL & BRICKWORKS — 2-Story Mill + Giant Sawblade Crest + Twin Kilns!
        b.add_chibi_wing((0.0, 0.45, z0), (4.55, 3.05, 2.38), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((0.0, 0.45, z0 + 2.34), (3.65, 2.50, 1.90), "cream_wall", th["roof"], "gable", th["trim"], th["base"])
        add_sawblade_emblem(b, (0.0, 0.45 - 1.26, top + 0.08), radius=0.76)
        add_brick_kiln_tower(b, (2.78, 0.45, z0), radius=0.88, height=5.15)
        add_stone_millwheel(b, (-2.68, 0.45, z0), radius=1.05)
        b.add_arched_door((-1.05, 0.45 - 1.52, z0), width=1.20, height=1.76)
        b.add_tall_shop_window((0.78, 0.45 - 1.52, z0 + 1.20), width=1.82, height=1.14, frame_sw=th["trim"])
        b.add_striped_canopy((0.78, 0.45 - 1.58, z0 + 2.10), width=2.14, depth=0.88, sw_a=th["accent"])
        for sx in (-0.95, 0.95):
            b.add_arched_window((sx, 0.45 - 1.25, z0 + 3.30), width=0.74, height=0.90, has_shutters=True, shutter_sw="roof_sage")
        add_plank_and_brick_pallets(b, (-2.55, -1.72, z0), rot_z_deg=8)

    elif var == "B":
        # GRAND MASONRY WORKS — Twin Stone Millwheels + 2-Story Slate Clerestory + Sawblade!
        b.add_chibi_wing((0.0, 0.45, z0), (4.55, 3.05, 2.38), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((0.0, 0.45, z0 + 2.34), (3.65, 2.50, 1.88), "plaza_cream", th["roof"], "mansard", th["trim"], th["base"])
        add_sawblade_emblem(b, (0.0, 0.45 - 1.25, top + 0.08), radius=0.74)
        for side in (-1.0, 1.0):
            add_stone_millwheel(b, (side * 2.68, 0.45, z0), radius=1.08)
            b.add_round_window((side * 0.95, 0.45 - 1.25, z0 + 3.30), radius=0.36)
        b.add_arched_door((-1.05, 0.45 - 1.52, z0), width=1.20, height=1.76)
        b.add_tall_shop_window((0.78, 0.45 - 1.52, z0 + 1.20), width=1.82, height=1.14, frame_sw=th["trim"])
        b.add_chimney((-1.55, 1.25, top - 0.12), width=0.56, height=1.50, has_smoke_puff=True)
        add_plank_and_brick_pallets(b, (2.15, -1.72, z0), rot_z_deg=-8)

    elif var == "C":
        # GRAND TWIN-KILN FOUNDRY — Symmetrical Twin Glowing Brick Kilns + Central 2-Story Hall!
        b.add_chibi_wing((0.0, 0.45, z0), (4.45, 3.05, 2.38), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((0.0, 0.45, z0 + 2.34), (3.55, 2.48, 1.88), "cream_wall", th["roof"], "hip", th["trim"], th["base"])
        for side in (-1.0, 1.0):
            add_brick_kiln_tower(b, (side * 2.75, 0.45, z0), radius=0.88, height=5.05, brick_sw="brick_red")
            b.add_arched_window((side * 0.92, 0.45 - 1.24, z0 + 3.30), width=0.72, height=0.90, has_shutters=True, shutter_sw=th["accent"])
        b.add_arched_door((0.0, 0.45 - 1.52, z0), width=1.20, height=1.76, has_awning=True, awning_sw=th["accent"])
        add_sawblade_emblem(b, (0.0, 0.45 - 1.24, top - 0.18), radius=0.68)
        add_plank_and_brick_pallets(b, (-2.55, -1.75, z0), rot_z_deg=6)

    else:  # var == "D"
        # GRAND TIMBER & BRICK COMPLEX — 2-Story Mill + Covered Rack + Kiln + Glowing Lanterns!
        b.add_chibi_wing((-0.55, 0.45, z0), (4.95, 3.05, 2.38), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((-0.55, 0.45, z0 + 2.34), (3.95, 2.50, 1.90), "cream_wall", th["roof"], "gable", th["trim"], th["base"])
        for sy in (-0.82, 1.68):
            b.add_capsule((3.18, sy, z0), (3.18, sy, z0 + 2.35), 0.10, 0.09, segs=8, swatch=th["trim"])
        b.add_rounded_box((1.88, 2.86, 0.20), loc=(2.50, 0.42, z0 + 2.48), rot_deg=(0, 16, 0), bevel=0.05, swatch=th["roof"])
        add_plank_and_brick_pallets(b, (2.40, 0.35, z0), rot_z_deg=90)
        add_sawblade_emblem(b, (-0.55, 0.45 - 1.28, top + 0.06), radius=0.72)
        b.add_arched_door((-1.62, 0.45 - 1.52, z0), width=1.20, height=1.76)
        b.add_tall_shop_window((0.42, 0.45 - 1.52, z0 + 1.20), width=1.96, height=1.14, frame_sw=th["trim"])
        for sx in (-1.52, 0.42):
            b.add_arched_window((sx, 0.45 - 1.25, z0 + 3.30), width=0.74, height=0.90, has_shutters=True, shutter_sw=th["accent"])
        b.add_chimney((-2.25, 1.25, top - 0.15), width=0.56, height=1.50, has_smoke_puff=True)
        b.add_hanging_lantern((3.00, -0.82, z0 + 2.28), chain_len=0.20, glow_idx=1)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 2.1: Building 16 B_MaterialWorkshop Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_material_lv1, 2: build_material_lv2, 3: build_material_lv3, 4: build_material_lv4}
    grid_objs = {}
    all_objs = []
    max_dx, max_dy = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = builders[lv](var)
            info = audit_mesh_object(obj, max_width=7.96, max_depth=5.96)
            max_dx = max(max_dx, info["dx"])
            max_dy = max(max_dy, info["dy"])
            export_pack2_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 B_MaterialWorkshop verified <= 8x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_MaterialWorkshop.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_MaterialWorkshop_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.28 if lv == 1 else (-2.50 if lv <= 3 else -2.65),
        dist_fn=lambda lv: 15.2 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 2.0 + (lv - 1) * 0.52,
    )
    print(f"[Done] 16 B_MaterialWorkshop Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
