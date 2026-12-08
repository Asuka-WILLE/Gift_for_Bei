"""
Art_Pack2 Batch 1 Building 1 — B_TuanziWarehouse Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 6.0m x 6.0m (3x3 primary 2m grid cells; geometry strictly centered <= 5.96m x 5.96m)
  - Doorway scale: Calibrated for 1.0m Tuanzi (wide double cargo doors ~1.62 - 1.76m tall)
  - Signature silhouette: Wide X-braced timber cargo doors, rooftop pulley hoist beam with hanging crate,
    stacked shipping crates, burlap grain sacks, wooden barrels, loading dock & glowing loft windows!
  - Progression:
      Lv1: Cozy timber supply shed + covered crate porch + stacked cargo boxes & barrels (~3.8 - 4.3m)
      Lv2: Expanded loading-dock storehouse + rooftop pulley hoist + cargo sacks & fence (~4.6 - 5.2m)
      Lv3: Two-story merchant warehouse + side grain silo / hoist loft + warm glowing windows (~5.5 - 6.2m)
      Lv4: Grand fairytale Central Trade Depot + twin hoist gables / silo tower + glowing lanterns (~6.3 - 7.1m)
  - Variants A / B / C / D:
      A: Honey-Timber Classic Cargo Barn (butter wall + caramel gable + front pulley hoist crane)
      B: Harbor Slate Silo Depot (cream wall + slate mansard + round timber-stone side silo + barrels)
      C: Brick-Peach Merchant Vault (blush wall + warm brick base + peach hip roof + cloth bundles)
      D: Forest Sage Supply Shed (mint wall + sage barn roof + side covered crate canopy + warm lantern)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_tuanzi_warehouse.py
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
    "A": {"wall": "butter_wall", "roof": "roof_caramel", "trim": "wood_dark", "accent": "awning_red",   "base": "stone_light", "crate": "wood_light"},
    "B": {"wall": "cream_wall",  "roof": "roof_slate",   "trim": "wood_mid",  "accent": "sky_pastel",   "base": "stone_mid",   "crate": "straw_hat"},
    "C": {"wall": "wall_peach",  "roof": "roof_peach",   "trim": "wood_dark", "accent": "maple_orange", "base": "brick_warm",  "crate": "wood_light"},
    "D": {"wall": "wall_mint",   "roof": "roof_sage",    "trim": "wood_mid",  "accent": "wheat_gold",   "base": "stone_warm",  "crate": "wood_light"},
}


def add_cargo_double_door(b, loc, width=1.64, height=1.68, rot_z_deg=0.0,
                          frame_sw="wood_mid", panel_sw="wood_dark", brace_sw="wood_light"):
    """Chunky storybook warehouse double cargo doors with X-bracing & brass handles."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((width + 0.16, 0.24, height + 0.10), loc=wpos((0, 0, height * 0.5 + 0.02)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch=frame_sw)
    b.add_rounded_box((width, 0.16, height), loc=wpos((0, -0.08, height * 0.5)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.03, swatch=panel_sw)
    # Center vertical split & X-brace timbers on each leaf
    b.add_rounded_box((0.08, 0.08, height - 0.08), loc=wpos((0, -0.15, height * 0.5)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch=frame_sw)
    half_w = width * 0.25
    for side in (-1.0, 1.0):
        cx = side * half_w
        b.add_capsule(wpos((cx - half_w * 0.72, -0.16, 0.14)),
                      wpos((cx + half_w * 0.72, -0.16, height - 0.14)), 0.042, 0.042, segs=6, swatch=brace_sw)
        b.add_capsule(wpos((cx + half_w * 0.72, -0.16, 0.14)),
                      wpos((cx - half_w * 0.72, -0.16, height - 0.14)), 0.042, 0.042, segs=6, swatch=brace_sw)
        b.add_sphere(0.055, loc=wpos((side * 0.14, -0.20, height * 0.48)), u_segs=8, v_segs=6, swatch="gold_bell")


def add_crate_stack(b, loc, count=3, scale=1.0, crate_sw="wood_light", rot_z_deg=0.0):
    """Plump wooden cargo crates with corner strapping & optional top bundle."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    s = scale
    boxes = [
        (0.0, 0.0, 0.30 * s, 0.62 * s, 0.62 * s, 0.58 * s, 4),
        (0.68 * s, 0.08 * s, 0.26 * s, 0.54 * s, 0.54 * s, 0.52 * s, -12),
        (0.28 * s, 0.04 * s, 0.80 * s, 0.50 * s, 0.50 * s, 0.46 * s, 18),
    ]
    for idx in range(min(count, len(boxes))):
        ox, oy, oz, sx, sy, sz, yaw = boxes[idx]
        b.add_rounded_box((sx, sy, sz), loc=wpos((ox, oy, oz)),
                          rot_deg=(0, 0, rot_z_deg + yaw), bevel=0.04 * s, swatch=crate_sw)
        b.add_rounded_box((sx * 1.04, sy * 1.04, sz * 0.16), loc=wpos((ox, oy, oz)),
                          rot_deg=(0, 0, rot_z_deg + yaw), bevel=0.02 * s, swatch="wood_dark")


def add_barrel_and_sacks(b, loc, scale=1.0, accent_sw="awning_red"):
    """Wooden banded barrel + plump tied grain sacks."""
    x, y, z = loc
    s = scale
    # Rounded wooden barrel
    prof = [(0, 0), (0.24 * s, 0), (0.30 * s, 0.32 * s), (0.24 * s, 0.64 * s), (0, 0.64 * s)]
    b.add_lathe(prof, segs=16, loc=(x, y, z), swatch="wood_mid")
    for hz in (0.16 * s, 0.48 * s):
        b.add_torus(0.28 * s, 0.024 * s, major_segs=16, minor_segs=6, loc=(x, y, z + hz), swatch="iron_dark")
    # Two plump burlap grain sacks leaning beside barrel
    b.add_sphere((0.24 * s, 0.22 * s, 0.30 * s), loc=(x + 0.44 * s, y - 0.08 * s, z + 0.26 * s),
                 u_segs=12, v_segs=8, swatch="straw_hat")
    b.add_torus(0.11 * s, 0.024 * s, major_segs=12, minor_segs=6, loc=(x + 0.44 * s, y - 0.08 * s, z + 0.50 * s), swatch=accent_sw)
    b.add_sphere((0.18 * s, 0.18 * s, 0.22 * s), loc=(x + 0.16 * s, y - 0.38 * s, z + 0.18 * s),
                 u_segs=10, v_segs=8, swatch="butter_wall")


def add_pulley_hoist(b, loc, reach=0.95, drop=0.72, has_crate=True, rot_z_deg=0.0):
    """Iconic warehouse roof gable hoist beam with pulley wheel, rope & dangling crate!"""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((0.20, reach, 0.20), loc=wpos((0, -reach * 0.45, 0)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch="wood_dark")
    b.add_capsule(wpos((0, -0.10, -0.35)), wpos((0, -reach * 0.68, -0.04)), 0.055, 0.055, segs=8, swatch="wood_mid")
    tip_y = -reach * 0.85
    b.add_cylinder(0.16, 0.16, 0.08, segs=14, loc=wpos((0, tip_y, -0.18)),
                   rot_deg=(0, 90, rot_z_deg), bevel_caps=0.02, swatch="iron_dark")
    b.add_capsule(wpos((0, tip_y, -0.18)), wpos((0, tip_y, -drop)), 0.024, 0.024, segs=6, swatch="straw_hat")
    if has_crate:
        b.add_rounded_box((0.52, 0.52, 0.48), loc=wpos((0, tip_y, -drop - 0.26)),
                          rot_deg=(0, 0, rot_z_deg + 14), bevel=0.04, swatch="wood_light")
        b.add_rounded_box((0.55, 0.55, 0.09), loc=wpos((0, tip_y, -drop - 0.26)),
                          rot_deg=(0, 0, rot_z_deg + 14), bevel=0.02, swatch="wood_dark")


def add_grain_silo(b, loc, radius=0.92, height=3.60, wall_sw="wood_light", roof_sw="roof_slate"):
    """Round timber/stone storage silo tower with banded iron hoops & conical cap."""
    x, y, z = loc
    b.add_cylinder(radius * 1.05, radius * 1.02, 0.34, segs=20, loc=(x, y, z + 0.17), bevel_caps=0.05, swatch="stone_mid")
    b.add_cylinder(radius, radius * 0.96, height, segs=20, loc=(x, y, z + 0.30 + height * 0.5), bevel_caps=0.04, swatch=wall_sw)
    for frac in (0.30, 0.62, 0.90):
        b.add_torus(radius * 1.00, 0.042, major_segs=20, minor_segs=6, loc=(x, y, z + 0.30 + height * frac), swatch="iron_dark")
    top_z = z + 0.30 + height
    b.add_cylinder(radius * 1.18, 0.10, 1.15, segs=20, loc=(x, y, top_z + 0.52), bevel_caps=0.04, swatch=roof_sw)
    b.add_sphere(0.14, loc=(x, y, top_z + 1.14), u_segs=10, v_segs=8, swatch="gold_bell")
    b.add_round_window((x, y - radius * 0.96, z + 0.30 + height * 0.72), radius=0.26)


def add_warehouse_sign(b, loc, scale=1.0, accent_sw="awning_red"):
    """Cozy hanging crate-emblem signboard."""
    x, y, z = loc
    s = scale
    b.add_rounded_box((1.36 * s, 0.14 * s, 0.58 * s), loc=(x, y, z), bevel=0.05 * s, swatch="wood_dark")
    b.add_rounded_box((1.18 * s, 0.08 * s, 0.42 * s), loc=(x, y - 0.05 * s, z), bevel=0.02 * s, swatch=accent_sw)
    b.add_rounded_box((0.36 * s, 0.14 * s, 0.30 * s), loc=(x, y - 0.10 * s, z), bevel=0.03 * s, swatch="wood_light")


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR TUANZI WAREHOUSE (6x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_warehouse_lv1(var):
    b = Pack2Builder(f"B_TuanziWarehouse_Lv1_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 1, terrace_sw="stone_warm", has_steps=False)

    if var == "A":
        top = b.add_chibi_wing((0.0, 0.48, z0), (3.65, 2.72, 2.25), th["wall"], th["roof"], "gable", th["trim"], th["base"])
        add_cargo_double_door(b, (0.0, 0.48 - 1.36, z0), width=1.60, height=1.62)
        add_pulley_hoist(b, (0.0, 0.48 - 1.36, z0 + 2.65), reach=0.88, drop=0.58, has_crate=True)
        add_crate_stack(b, (-1.95, -1.55, z0), count=3, scale=0.92, crate_sw=th["crate"])
        add_barrel_and_sacks(b, (1.55, -1.55, z0), scale=0.92, accent_sw=th["accent"])
        b.add_round_window((1.35, 0.48 - 1.34, z0 + 1.48), radius=0.28)

    elif var == "B":
        top = b.add_chibi_wing((-0.48, 0.48, z0), (3.15, 2.65, 2.22), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        add_grain_silo(b, (1.68, 0.55, z0), radius=0.82, height=2.55, wall_sw="cream_wall", roof_sw=th["roof"])
        add_cargo_double_door(b, (-0.48, 0.48 - 1.32, z0), width=1.54, height=1.62)
        add_crate_stack(b, (-1.85, -1.52, z0), count=2, scale=0.92, crate_sw=th["crate"])
        add_barrel_and_sacks(b, (1.35, -1.55, z0), scale=0.90, accent_sw=th["accent"])

    elif var == "C":
        top = b.add_chibi_wing((0.0, 0.48, z0), (3.65, 2.68, 2.25), th["wall"], th["roof"], "hip", th["trim"], th["base"])
        add_cargo_double_door(b, (-0.65, 0.48 - 1.34, z0), width=1.52, height=1.62)
        b.add_arched_window((1.05, 0.48 - 1.34, z0 + 1.25), width=0.76, height=0.88, has_shutters=True, shutter_sw=th["accent"])
        add_warehouse_sign(b, (0.0, 0.48 - 1.38, z0 + 2.48), scale=0.92, accent_sw=th["accent"])
        add_crate_stack(b, (1.10, -1.55, z0), count=3, scale=0.90, crate_sw=th["crate"])
        add_barrel_and_sacks(b, (-1.85, -1.52, z0), scale=0.88, accent_sw=th["accent"])

    else:  # var == "D"
        top = b.add_chibi_wing((-0.45, 0.48, z0), (3.25, 2.68, 2.22), th["wall"], th["roof"], "gable", th["trim"], th["base"])
        # Side covered timber crate lean-to
        for sy in (-0.65, 1.35):
            b.add_capsule((2.05, sy, z0), (2.05, sy, z0 + 1.78), 0.08, 0.07, segs=8, swatch=th["trim"])
        b.add_rounded_box((1.35, 2.35, 0.16), loc=(1.58, 0.35, z0 + 1.92), rot_deg=(0, 18, 0), bevel=0.04, swatch=th["roof"])
        add_crate_stack(b, (1.35, 0.15, z0), count=3, scale=0.95, crate_sw=th["crate"])
        add_cargo_double_door(b, (-0.45, 0.48 - 1.34, z0), width=1.56, height=1.62)
        b.add_hanging_lantern((1.88, -0.65, z0 + 1.72), chain_len=0.18, glow_idx=1)
        add_barrel_and_sacks(b, (-1.85, -1.52, z0), scale=0.90, accent_sw=th["accent"])

    return b.build_object(ground_to_zero=True)


def build_warehouse_lv2(var):
    b = Pack2Builder(f"B_TuanziWarehouse_Lv2_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 2, terrace_sw="stone_warm")
    # Timber loading dock deck at front
    b.add_rounded_box((4.45, 0.95, 0.26), loc=(0.0, -1.15, z0 + 0.13), bevel=0.05, swatch="wood_mid")

    if var == "A":
        top = b.add_chibi_wing((0.0, 0.56, z0), (4.15, 2.78, 2.45), th["wall"], th["roof"], "gable", th["trim"], th["base"])
        add_cargo_double_door(b, (0.0, 0.56 - 1.38, z0 + 0.24), width=1.68, height=1.66)
        add_pulley_hoist(b, (0.0, 0.56 - 1.38, z0 + 3.12), reach=1.02, drop=0.72, has_crate=True)
        for sx in (-1.45, 1.45):
            b.add_round_window((sx, 0.56 - 1.38, z0 + 1.56), radius=0.30)
        add_crate_stack(b, (-1.98, -1.68, z0), count=3, scale=0.95, crate_sw=th["crate"])
        add_barrel_and_sacks(b, (1.42, -1.65, z0), scale=0.95, accent_sw=th["accent"])

    elif var == "B":
        top = b.add_chibi_wing((-0.52, 0.56, z0), (3.45, 2.75, 2.42), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        add_grain_silo(b, (1.76, 0.55, z0), radius=0.88, height=3.15, wall_sw="cream_wall", roof_sw=th["roof"])
        add_cargo_double_door(b, (-0.52, 0.56 - 1.36, z0 + 0.24), width=1.62, height=1.66)
        add_pulley_hoist(b, (-0.52, 0.56 - 1.36, z0 + 2.95), reach=0.92, drop=0.62, has_crate=True)
        add_crate_stack(b, (-1.92, -1.68, z0), count=3, scale=0.92, crate_sw=th["crate"])
        add_barrel_and_sacks(b, (1.45, -1.68, z0), scale=0.95, accent_sw=th["accent"])

    elif var == "C":
        top = b.add_chibi_wing((0.0, 0.56, z0), (4.15, 2.78, 2.45), th["wall"], th["roof"], "hip", th["trim"], th["base"])
        add_cargo_double_door(b, (-0.75, 0.56 - 1.38, z0 + 0.24), width=1.64, height=1.66)
        b.add_tall_shop_window((1.05, 0.56 - 1.38, z0 + 1.35), width=1.22, height=0.98, frame_sw=th["trim"])
        b.add_striped_canopy((1.05, 0.56 - 1.44, z0 + 2.10), width=1.48, depth=0.76, sw_a=th["accent"])
        add_warehouse_sign(b, (0.0, 0.56 - 1.42, z0 + 2.78), scale=1.02, accent_sw=th["accent"])
        add_crate_stack(b, (1.22, -1.72, z0), count=3, scale=0.95, crate_sw=th["crate"])
        add_barrel_and_sacks(b, (-1.92, -1.68, z0), scale=0.92, accent_sw=th["accent"])

    else:  # var == "D"
        top = b.add_chibi_wing((-0.52, 0.56, z0), (3.45, 2.75, 2.42), th["wall"], th["roof"], "gable", th["trim"], th["base"])
        for sy in (-0.68, 1.45):
            b.add_capsule((2.12, sy, z0), (2.12, sy, z0 + 1.98), 0.09, 0.08, segs=8, swatch=th["trim"])
        b.add_rounded_box((1.55, 2.52, 0.18), loc=(1.58, 0.38, z0 + 2.12), rot_deg=(0, 18, 0), bevel=0.05, swatch=th["roof"])
        add_crate_stack(b, (1.30, 0.12, z0), count=3, scale=1.0, crate_sw=th["crate"])
        add_cargo_double_door(b, (-0.52, 0.56 - 1.36, z0 + 0.24), width=1.64, height=1.66)
        b.add_hanging_lantern((1.95, -0.68, z0 + 1.92), chain_len=0.20, glow_idx=1)
        b.add_picket_fence((-2.35, -2.28, z0 - 0.10), (-1.15, -2.28, z0 - 0.10), height=0.58, swatch="wood_light")
        add_barrel_and_sacks(b, (-1.85, -1.65, z0), scale=0.94, accent_sw=th["accent"])

    return b.build_object(ground_to_zero=True)


def build_warehouse_lv3(var):
    b = Pack2Builder(f"B_TuanziWarehouse_Lv3_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 3, terrace_sw="stone_warm")
    b.add_rounded_box((4.65, 0.96, 0.28), loc=(0.0, -1.18, z0 + 0.14), bevel=0.05, swatch="wood_mid")

    if var == "A":
        b.add_chibi_wing((0.0, 0.58, z0), (4.45, 2.82, 2.28), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((0.0, 0.58, z0 + 2.24), (3.65, 2.42, 1.75), "cream_wall", th["roof"], "gable", th["trim"], th["base"])
        add_cargo_double_door(b, (0.0, 0.58 - 1.40, z0 + 0.26), width=1.74, height=1.70)
        add_pulley_hoist(b, (0.0, 0.58 - 1.20, z0 + 4.45), reach=1.08, drop=0.82, has_crate=True)
        for sx in (-1.05, 1.05):
            b.add_arched_window((sx, 0.58 - 1.20, z0 + 3.12), width=0.72, height=0.88, has_shutters=True, shutter_sw=th["accent"])
        add_crate_stack(b, (-2.05, -1.72, z0), count=3, scale=0.98, crate_sw=th["crate"])
        add_barrel_and_sacks(b, (1.52, -1.70, z0), scale=0.98, accent_sw=th["accent"])

    elif var == "B":
        b.add_chibi_wing((-0.52, 0.58, z0), (3.65, 2.80, 2.28), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((-0.52, 0.58, z0 + 2.24), (3.05, 2.38, 1.72), "plaza_cream", th["roof"], "mansard", th["trim"], th["base"])
        add_grain_silo(b, (1.82, 0.56, z0), radius=0.90, height=4.25, wall_sw="cream_wall", roof_sw=th["roof"])
        add_cargo_double_door(b, (-0.52, 0.58 - 1.40, z0 + 0.26), width=1.68, height=1.70)
        add_pulley_hoist(b, (-0.52, 0.58 - 1.18, z0 + 4.25), reach=0.98, drop=0.72, has_crate=True)
        b.add_arched_window((-0.52, 0.58 - 1.18, z0 + 3.12), width=0.86, height=0.90)
        add_crate_stack(b, (-2.05, -1.72, z0), count=3, scale=0.96, crate_sw=th["crate"])
        add_barrel_and_sacks(b, (1.42, -1.72, z0), scale=0.96, accent_sw=th["accent"])

    elif var == "C":
        b.add_chibi_wing((0.0, 0.56, z0), (4.45, 2.82, 2.28), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((0.0, 0.56, z0 + 2.24), (3.55, 2.40, 1.72), "cream_wall", th["roof"], "hip", th["trim"], th["base"])
        add_cargo_double_door(b, (-0.82, 0.56 - 1.40, z0 + 0.26), width=1.68, height=1.70)
        b.add_tall_shop_window((1.12, 0.56 - 1.40, z0 + 1.38), width=1.28, height=1.02, frame_sw=th["trim"])
        b.add_striped_canopy((1.12, 0.56 - 1.46, z0 + 2.15), width=1.52, depth=0.80, sw_a=th["accent"])
        add_warehouse_sign(b, (0.0, 0.56 - 1.24, z0 + 4.30), scale=1.10, accent_sw=th["accent"])
        for sx in (-0.95, 0.95):
            b.add_arched_window((sx, 0.56 - 1.20, z0 + 3.12), width=0.72, height=0.88, has_shutters=True, shutter_sw=th["accent"])
        add_crate_stack(b, (1.35, -1.74, z0), count=3, scale=0.98, crate_sw=th["crate"])
        add_barrel_and_sacks(b, (-2.02, -1.72, z0), scale=0.95, accent_sw=th["accent"])

    else:  # var == "D"
        b.add_chibi_wing((-0.52, 0.56, z0), (3.65, 2.80, 2.28), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((-0.52, 0.56, z0 + 2.24), (3.05, 2.38, 1.72), "cream_wall", th["roof"], "gable", th["trim"], th["base"])
        for sy in (-0.68, 1.50):
            b.add_capsule((2.15, sy, z0), (2.15, sy, z0 + 2.15), 0.095, 0.085, segs=8, swatch=th["trim"])
        b.add_rounded_box((1.62, 2.58, 0.18), loc=(1.58, 0.40, z0 + 2.28), rot_deg=(0, 18, 0), bevel=0.05, swatch=th["roof"])
        add_crate_stack(b, (1.32, 0.15, z0), count=3, scale=1.02, crate_sw=th["crate"])
        add_cargo_double_door(b, (-0.52, 0.56 - 1.40, z0 + 0.26), width=1.68, height=1.70)
        add_pulley_hoist(b, (-0.52, 0.56 - 1.18, z0 + 4.35), reach=0.98, drop=0.72, has_crate=True)
        b.add_hanging_lantern((1.95, -0.68, z0 + 2.08), chain_len=0.22, glow_idx=1)
        b.add_arched_window((-0.52, 0.56 - 1.18, z0 + 3.12), width=0.84, height=0.88, has_shutters=True, shutter_sw=th["accent"])
        add_barrel_and_sacks(b, (-1.95, -1.72, z0), scale=0.96, accent_sw=th["accent"])

    return b.build_object(ground_to_zero=True)


def build_warehouse_lv4(var):
    b = Pack2Builder(f"B_TuanziWarehouse_Lv4_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 4, terrace_sw="stone_warm")
    b.add_rounded_box((4.85, 0.98, 0.30), loc=(0.0, -1.22, z0 + 0.15), bevel=0.05, swatch="wood_mid")

    if var == "A":
        # GRAND TIMBER CENTRAL DEPOT — 2-Story Barn + Twin Hoist Gables + Glowing Lanterns!
        b.add_chibi_wing((0.0, 0.56, z0), (4.65, 2.88, 2.38), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((0.0, 0.56, z0 + 2.34), (3.85, 2.46, 1.92), "cream_wall", th["roof"], "gable", th["trim"], th["base"])
        add_cargo_double_door(b, (0.0, 0.56 - 1.44, z0 + 0.28), width=1.82, height=1.74)
        add_pulley_hoist(b, (0.0, 0.56 - 1.22, top - 0.18), reach=1.16, drop=0.90, has_crate=True)
        for sx in (-1.15, 1.15):
            b.add_arched_window((sx, 0.56 - 1.22, z0 + 3.32), width=0.76, height=0.92, has_shutters=True, shutter_sw=th["accent"])
            b.add_hanging_lantern((sx * 1.48, -1.52, z0 + 2.15), chain_len=0.18, glow_idx=1)
        b.add_chimney((-1.65, 1.20, top - 0.15), width=0.56, height=1.45, has_smoke_puff=True)
        add_crate_stack(b, (-2.12, -1.78, z0), count=3, scale=1.02, crate_sw=th["crate"])
        add_barrel_and_sacks(b, (1.58, -1.76, z0), scale=1.02, accent_sw=th["accent"])

    elif var == "B":
        # GRAND HARBOR TWIN-SILO DEPOT — Central 2-Story Depot + Symmetrical Twin Grain Silos!
        b.add_chibi_wing((0.0, 0.56, z0), (3.55, 2.84, 2.36), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((0.0, 0.56, z0 + 2.32), (2.95, 2.40, 1.88), "plaza_cream", th["roof"], "mansard", th["trim"], th["base"])
        for side in (-1.0, 1.0):
            add_grain_silo(b, (side * 1.88, 0.52, z0), radius=0.82, height=4.45, wall_sw="cream_wall", roof_sw=th["roof"])
        add_cargo_double_door(b, (0.0, 0.56 - 1.42, z0 + 0.28), width=1.74, height=1.74)
        add_pulley_hoist(b, (0.0, 0.56 - 1.20, z0 + 4.48), reach=1.04, drop=0.80, has_crate=True)
        b.add_arched_window((0.0, 0.56 - 1.20, z0 + 3.28), width=0.92, height=0.94)
        add_crate_stack(b, (-2.05, -1.76, z0), count=3, scale=0.96, crate_sw=th["crate"])
        add_barrel_and_sacks(b, (1.52, -1.76, z0), scale=0.98, accent_sw=th["accent"])

    elif var == "C":
        # GRAND MERCHANT VAULT HALL — 2-Story Vault + Rooftop Bell Cupola + Dual Canopy!
        b.add_chibi_wing((0.0, 0.54, z0), (4.65, 2.86, 2.38), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((0.0, 0.54, z0 + 2.34), (3.75, 2.44, 1.88), "cream_wall", th["roof"], "hip", th["trim"], th["base"])
        # Cute rooftop lantern cupola
        b.add_chibi_wing((0.0, 0.54, top - 0.12), (1.15, 1.15, 0.85), "plaza_cream", th["accent"], "hip", th["trim"], "stone_light")
        b.add_round_window((0.0, 0.54 - 0.58, top + 0.30), radius=0.25)
        add_cargo_double_door(b, (0.0, 0.54 - 1.42, z0 + 0.28), width=1.76, height=1.74)
        for sx in (-1.52, 1.52):
            b.add_tall_shop_window((sx, 0.54 - 1.42, z0 + 1.38), width=1.02, height=0.98, frame_sw=th["trim"])
            b.add_striped_canopy((sx, 0.54 - 1.48, z0 + 2.12), width=1.24, depth=0.78, sw_a=th["accent"])
        for sx in (-0.98, 0.98):
            b.add_arched_window((sx, 0.54 - 1.22, z0 + 3.30), width=0.74, height=0.90, has_shutters=True, shutter_sw=th["accent"])
        add_crate_stack(b, (-2.10, -1.78, z0), count=3, scale=0.98, crate_sw=th["crate"])
        add_barrel_and_sacks(b, (1.58, -1.78, z0), scale=0.98, accent_sw=th["accent"])

    else:  # var == "D"
        # GRAND FOREST LOGISTICS HALL — 2-Story Sage Depot + Covered Cargo Wing + Roof Hoist!
        b.add_chibi_wing((-0.48, 0.54, z0), (3.85, 2.86, 2.38), th["wall"], th["roof"], "mansard", th["trim"], th["base"])
        top = b.add_chibi_wing((-0.48, 0.54, z0 + 2.34), (3.18, 2.42, 1.90), "cream_wall", th["roof"], "gable", th["trim"], th["base"])
        for sy in (-0.72, 1.56):
            b.add_capsule((2.18, sy, z0), (2.18, sy, z0 + 2.28), 0.10, 0.09, segs=8, swatch=th["trim"])
        b.add_rounded_box((1.65, 2.68, 0.20), loc=(1.58, 0.42, z0 + 2.42), rot_deg=(0, 18, 0), bevel=0.05, swatch=th["roof"])
        add_crate_stack(b, (1.30, 0.18, z0), count=3, scale=1.05, crate_sw=th["crate"])
        add_cargo_double_door(b, (-0.48, 0.54 - 1.42, z0 + 0.28), width=1.74, height=1.74)
        add_pulley_hoist(b, (-0.48, 0.54 - 1.20, top - 0.16), reach=1.08, drop=0.82, has_crate=True)
        for sx in (-1.35, 0.35):
            b.add_arched_window((sx, 0.54 - 1.20, z0 + 3.30), width=0.68, height=0.88, has_shutters=True, shutter_sw=th["accent"])
        b.add_hanging_lantern((1.98, -0.72, z0 + 2.18), chain_len=0.22, glow_idx=1)
        add_barrel_and_sacks(b, (-2.05, -1.78, z0), scale=1.0, accent_sw=th["accent"])

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 1.1: Building 16 B_TuanziWarehouse Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_warehouse_lv1, 2: build_warehouse_lv2, 3: build_warehouse_lv3, 4: build_warehouse_lv4}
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

    print(f"[Audit] All 16 B_TuanziWarehouse verified <= 6x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_TuanziWarehouse.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_TuanziWarehouse_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.28 if lv == 1 else (-2.50 if lv <= 3 else -2.62),
        dist_fn=lambda lv: 12.8 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 1.95 + (lv - 1) * 0.48,
    )
    print(f"[Done] 16 B_TuanziWarehouse Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
