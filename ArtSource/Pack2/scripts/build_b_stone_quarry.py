"""
Art_Pack2 Batch 1 Building 2 — B_StoneQuarry Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 6.0m x 6.0m (3x3 primary 2m grid cells; geometry strictly centered <= 5.96m x 5.96m)
  - Scale: Calibrated for 1.0m Tuanzi Miners (reusing Pack1 A_Hat_Miner + A_Prop_Miner_Pickaxe!)
  - Signature silhouette: Sculpted rounded boulder cliff / quarry face with glowing crystal clusters,
    timber mine-tunnel portal with warm lantern, miniature rail track + ore mine cart,
    wooden stone-hoist crane & glowing miner cabin!
  - Progression:
      Lv1: Open quarry rock face + timber mine portal + rail spur & ore cart + rock pile (~3.4 - 4.0m)
      Lv2: Expanded quarry camp + cozy miner tool cabin + stone-sorting hopper + glowing lantern (~4.3 - 5.0m)
      Lv3: Terraced cliff mineworks + tall timber derrick crane + enclosed mine office + double rails (~5.3 - 6.1m)
      Lv4: Grand fairytale Crystal & Stone Quarry Works + 2-story miner lodge + twin-beam hoist + glowing veins (~6.2 - 7.0m)
  - Variants A / B / C / D:
      A: Classic Granite & Timber Quarry (gray boulders + caramel miner cabin + classic iron mine cart)
      B: Aqua Crystal Cavern Station (pastel stone + glowing FairyGlow & crystal_cyan clusters + slate roof)
      C: Rose-Quartz & Sandstone Quarry (warm sandstone cliff + crystal_pink gems + peach sorting cabin)
      D: Deep-Iron Derrick Stoneworks (mossy boulders + tall hoisting derrick + sage stonecutter lodge)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_stone_quarry.py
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
    "A": {"rock": "stone_mid",  "rock2": "stone_light", "roof": "roof_caramel", "wall": "wood_light",  "crystal": "crystal_cyan", "glow_idx": 1},
    "B": {"rock": "stone_light","rock2": "stone_mid",   "roof": "roof_slate",   "wall": "cream_wall",  "crystal": "crystal_cyan", "glow_idx": 2},
    "C": {"rock": "sandstone",  "rock2": "stone_warm",  "roof": "roof_peach",   "wall": "butter_wall", "crystal": "crystal_pink", "glow_idx": 1},
    "D": {"rock": "stone_mid",  "rock2": "moss_green",  "roof": "roof_sage",    "wall": "cream_wall",  "crystal": "crystal_cyan", "glow_idx": 1},
}


def add_quarry_cliff(b, loc, size_xyz, rock_sw="stone_mid", rock2_sw="stone_light", crystal_sw="crystal_cyan", glow_crystals=True):
    """Chunky rounded storybook quarry cliff mass with embedded crystal clusters."""
    sx, sy, sz = size_xyz
    x, y, z = loc
    b.add_rounded_box((sx, sy, sz), loc=(x, y, z + sz * 0.5), bevel=0.38, swatch=rock_sw, taper_top=0.76)
    # Sculpted secondary boulder ledges & craggy cliff facets (strictly inside cliff envelope)
    for ox, oy, oz, rx, ry, rz, sw in [
        (-sx * 0.28, -sy * 0.16, sz * 0.30, sx * 0.24, sy * 0.30, sz * 0.34, rock2_sw),
        ( sx * 0.28,  sy * 0.10, sz * 0.44, sx * 0.24, sy * 0.30, sz * 0.40, rock_sw),
        (-sx * 0.14,  sy * 0.04, sz * 0.86, sx * 0.30, sy * 0.28, sz * 0.28, rock2_sw),
        ( sx * 0.18, -sy * 0.18, sz * 0.68, sx * 0.20, sy * 0.22, sz * 0.22, rock2_sw),
    ]:
        b.add_sphere((rx, ry, rz), loc=(x + ox, y + oy, z + oz), u_segs=12, v_segs=8, swatch=sw)

    # Prominent multi-shard crystal outcrops protruding proudly from cliff front & crest!
    for ox, oy, oz, tilt_x, tilt_y, h in [
        (-sx * 0.30, -sy * 0.44, sz * 0.56, -34,  22, 0.88),
        ( sx * 0.26, -sy * 0.40, sz * 0.70, -28, -26, 0.96),
        ( 0.04,      -sy * 0.20, sz * 1.04, -14,  16, 0.95),
    ]:
        mat_i = 2 if glow_crystals else 0
        sw = "fairy_glow" if glow_crystals else crystal_sw
        b.add_cylinder(0.20, 0.04, h, segs=6, loc=(x + ox, y + oy, z + oz),
                       rot_deg=(tilt_x, tilt_y, 0), bevel_caps=0.02, swatch=sw, mat_index=mat_i)
        b.add_cylinder(0.14, 0.03, h * 0.72, segs=6, loc=(x + ox + 0.16, y + oy - 0.08, z + oz - 0.10),
                       rot_deg=(tilt_x - 16, tilt_y + 24, 0), bevel_caps=0.02, swatch=crystal_sw)
        b.add_cylinder(0.11, 0.025, h * 0.56, segs=6, loc=(x + ox - 0.15, y + oy - 0.06, z + oz - 0.14),
                       rot_deg=(tilt_x + 12, tilt_y - 24, 0), bevel_caps=0.015, swatch=crystal_sw)


def add_mine_portal(b, loc, width=1.42, height=1.72, glow_idx=1):
    """Timber-framed chibi mine shaft entrance with warm hanging miner lantern."""
    x, y, z = loc
    # Dark cave recess
    b.add_rounded_box((width * 0.86, 0.38, height * 0.88), loc=(x, y + 0.10, z + height * 0.44),
                      bevel=0.06, swatch="iron_dark")
    # Chunky timber posts & header beam
    for sx in (-width * 0.48, width * 0.48):
        b.add_rounded_box((0.22, 0.28, height), loc=(x + sx, y - 0.06, z + height * 0.5), bevel=0.04, swatch="wood_mid")
    b.add_rounded_box((width + 0.36, 0.34, 0.24), loc=(x, y - 0.06, z + height + 0.06), bevel=0.05, swatch="wood_dark")
    # Diagonal knee braces
    for side in (-1.0, 1.0):
        b.add_capsule((x + side * (width * 0.44), y - 0.08, z + height * 0.68),
                      (x + side * (width * 0.18), y - 0.08, z + height), 0.05, 0.05, segs=8, swatch="wood_light")
    b.add_hanging_lantern((x, y - 0.16, z + height - 0.04), chain_len=0.14, scale=0.96, glow_idx=glow_idx)


def add_rail_and_minecart(b, loc, rail_len=2.10, rot_z_deg=0.0, ore_sw="crystal_cyan", glow_ore=False):
    """Miniature timber-sleeper iron rail spur with plump ore mine cart!"""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    # Sleepers & iron rails
    n_ties = max(4, int(rail_len / 0.34))
    for i in range(n_ties):
        ty = -rail_len * 0.46 + (i / max(1, n_ties - 1)) * (rail_len * 0.92)
        b.add_rounded_box((0.88, 0.12, 0.06), loc=wpos((0, ty, 0.03)), rot_deg=(0, 0, rot_z_deg), bevel=0.015, swatch="wood_dark")
    for sx in (-0.30, 0.30):
        b.add_rounded_box((0.06, rail_len, 0.07), loc=wpos((sx, 0, 0.07)), rot_deg=(0, 0, rot_z_deg), bevel=0.015, swatch="metal_soft")

    # Plump tapered iron mine cart seated at y = -rail_len * 0.15
    cy = -rail_len * 0.15
    for sx in (-0.30, 0.30):
        for wy in (cy - 0.28, cy + 0.28):
            b.add_cylinder(0.14, 0.14, 0.07, segs=12, loc=wpos((sx, wy, 0.18)),
                           rot_deg=(0, 90, rot_z_deg), bevel_caps=0.015, swatch="iron_dark")
    b.add_rounded_box((0.76, 1.02, 0.56), loc=wpos((0, cy, 0.52)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.06, swatch="iron_dark", taper_top=1.14)
    b.add_rounded_box((0.86, 1.12, 0.08), loc=wpos((0, cy, 0.78)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.025, swatch="copper_warm")
    # Mound of stone & sparkling ore inside cart!
    for ox, oy, oz, r, sw, mi in [
        (0.0, cy, 0.84, 0.24, "stone_light", 0),
        (-0.18, cy - 0.18, 0.86, 0.16, "fairy_glow" if glow_ore else ore_sw, 2 if glow_ore else 0),
        ( 0.18, cy + 0.15, 0.88, 0.17, ore_sw, 0),
    ]:
        b.add_sphere((r, r, r * 0.82), loc=wpos((ox, oy, oz)), u_segs=10, v_segs=8, swatch=sw, mat_index=mi)


def add_derrick_crane(b, loc, height=3.20, arm_len=1.45, rot_z_deg=-24.0):
    """Chunky timber quarry hoisting derrick crane with hanging stone block."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_cylinder(0.32, 0.26, 0.32, segs=12, loc=wpos((0, 0, 0.16)), bevel_caps=0.05, swatch="stone_mid")
    b.add_capsule(wpos((0, 0, 0.22)), wpos((0, 0, height)), 0.12, 0.095, segs=10, swatch="wood_mid")
    b.add_capsule(wpos((-0.65, 0.45, 0.12)), wpos((0, 0, height * 0.65)), 0.075, 0.065, segs=8, swatch="wood_dark")
    # Slanted jib arm pointing along -Y
    tip = (0, -arm_len, height + 0.32)
    b.add_capsule(wpos((0, 0, height * 0.72)), wpos(tip), 0.085, 0.07, segs=8, swatch="wood_dark")
    b.add_capsule(wpos((0, 0, height)), wpos(tip), 0.032, 0.032, segs=6, swatch="iron_dark")
    # Hanging rope & cut stone block
    b.add_capsule(wpos(tip), wpos((0, -arm_len, height - 0.95)), 0.025, 0.025, segs=6, swatch="straw_hat")
    b.add_rounded_box((0.56, 0.56, 0.46), loc=wpos((0, -arm_len, height - 1.18)),
                      rot_deg=(0, 0, rot_z_deg + 16), bevel=0.05, swatch="stone_light")


def add_cut_stone_pile(b, loc, scale=1.0, rock_sw="stone_light"):
    """Stacked dressed quarry stone blocks + cartoon pickaxe leaning on them."""
    x, y, z = loc
    s = scale
    b.add_rounded_box((0.68 * s, 0.52 * s, 0.36 * s), loc=(x, y, z + 0.18 * s), bevel=0.04 * s, swatch=rock_sw)
    b.add_rounded_box((0.64 * s, 0.50 * s, 0.34 * s), loc=(x + 0.66 * s, y + 0.08 * s, z + 0.17 * s), rot_deg=(0, 0, -10), bevel=0.04 * s, swatch="stone_warm")
    b.add_rounded_box((0.58 * s, 0.46 * s, 0.34 * s), loc=(x + 0.32 * s, y + 0.04 * s, z + 0.50 * s), rot_deg=(0, 0, 12), bevel=0.04 * s, swatch=rock_sw)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR STONE QUARRY (6x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_quarry_lv1(var):
    b = Pack2Builder(f"B_StoneQuarry_Lv1_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 1, terrace_sw="stone_warm", has_steps=False)
    glow_c = (var == "B")

    if var == "A":
        add_quarry_cliff(b, (0.0, 1.15, z0), (4.45, 2.35, 2.65), th["rock"], th["rock2"], th["crystal"], glow_c)
        add_mine_portal(b, (-0.35, -0.02, z0), width=1.42, height=1.68, glow_idx=th["glow_idx"])
        add_rail_and_minecart(b, (-0.35, -1.25, z0), rail_len=2.15, ore_sw=th["crystal"], glow_ore=glow_c)
        add_cut_stone_pile(b, (1.28, -1.55, z0), scale=0.95, rock_sw=th["rock2"])

    elif var == "B":
        add_quarry_cliff(b, (-0.42, 1.10, z0), (4.05, 2.35, 2.75), th["rock"], th["rock2"], th["crystal"], True)
        add_mine_portal(b, (-0.42, -0.05, z0), width=1.42, height=1.68, glow_idx=2)
        add_rail_and_minecart(b, (-0.42, -1.25, z0), rail_len=2.15, ore_sw=th["crystal"], glow_ore=True)
        # Small crystal-lamp survey post
        b.add_capsule((1.82, -1.25, z0), (1.82, -1.25, z0 + 2.10), 0.08, 0.07, segs=8, swatch="wood_dark")
        b.add_hanging_lantern((1.82, -1.45, z0 + 2.02), chain_len=0.14, glow_idx=2)
        add_cut_stone_pile(b, (1.15, -1.65, z0), scale=0.88, rock_sw=th["rock"])

    elif var == "C":
        add_quarry_cliff(b, (0.35, 1.12, z0), (4.25, 2.35, 2.60), th["rock"], th["rock2"], th["crystal"], False)
        add_mine_portal(b, (0.35, -0.04, z0), width=1.42, height=1.68, glow_idx=1)
        add_rail_and_minecart(b, (0.35, -1.25, z0), rail_len=2.10, ore_sw=th["crystal"], glow_ore=False)
        add_cut_stone_pile(b, (-2.02, -1.55, z0), scale=0.95, rock_sw=th["rock2"])

    else:  # var == "D"
        add_quarry_cliff(b, (-0.55, 1.15, z0), (3.85, 2.35, 2.65), th["rock"], th["rock2"], th["crystal"], False)
        add_mine_portal(b, (-0.55, -0.02, z0), width=1.42, height=1.68, glow_idx=1)
        add_derrick_crane(b, (1.72, 0.35, z0), height=3.10, arm_len=1.32, rot_z_deg=-28)
        add_cut_stone_pile(b, (-2.05, -1.62, z0), scale=0.92, rock_sw="stone_light")

    return b.build_object(ground_to_zero=True)


def build_quarry_lv2(var):
    b = Pack2Builder(f"B_StoneQuarry_Lv2_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 2, terrace_sw="stone_warm")
    glow_c = (var == "B")

    if var == "A":
        add_quarry_cliff(b, (-0.82, 1.15, z0), (3.45, 2.35, 2.95), th["rock"], th["rock2"], th["crystal"], glow_c)
        add_mine_portal(b, (-0.82, -0.02, z0), width=1.42, height=1.70, glow_idx=1)
        add_rail_and_minecart(b, (-0.82, -1.28, z0), rail_len=2.20, ore_sw=th["crystal"])
        # Cozy miner tool cabin on right
        b.add_chibi_wing((1.55, 0.72, z0), (1.78, 2.05, 1.95), th["wall"], th["roof"], "gable", "wood_dark", "stone_mid")
        b.add_arched_window((1.55, 0.72 - 1.02, z0 + 1.05), width=0.72, height=0.84)
        add_cut_stone_pile(b, (1.12, -1.72, z0), scale=0.95, rock_sw=th["rock2"])

    elif var == "B":
        add_quarry_cliff(b, (-0.75, 1.15, z0), (3.55, 2.35, 3.05), th["rock"], th["rock2"], th["crystal"], True)
        add_mine_portal(b, (-0.75, -0.02, z0), width=1.42, height=1.70, glow_idx=2)
        add_rail_and_minecart(b, (-0.75, -1.28, z0), rail_len=2.20, ore_sw=th["crystal"], glow_ore=True)
        b.add_chibi_wing((1.58, 0.72, z0), (1.75, 2.00, 1.98), th["wall"], th["roof"], "hip", "wood_mid", "stone_light")
        b.add_round_window((1.58, 0.72 - 1.00, z0 + 1.08), radius=0.32)
        add_cut_stone_pile(b, (1.15, -1.72, z0), scale=0.92, rock_sw=th["rock"])

    elif var == "C":
        add_quarry_cliff(b, (0.78, 1.15, z0), (3.55, 2.35, 2.95), th["rock"], th["rock2"], th["crystal"], False)
        add_mine_portal(b, (0.78, -0.02, z0), width=1.42, height=1.70, glow_idx=1)
        add_rail_and_minecart(b, (0.78, -1.28, z0), rail_len=2.20, ore_sw=th["crystal"])
        b.add_chibi_wing((-1.55, 0.72, z0), (1.78, 2.02, 1.98), th["wall"], th["roof"], "mansard", "wood_mid", "stone_warm")
        b.add_arched_window((-1.55, 0.72 - 1.00, z0 + 1.05), width=0.72, height=0.84)
        add_cut_stone_pile(b, (-1.95, -1.72, z0), scale=0.95, rock_sw=th["rock2"])

    else:  # var == "D"
        add_quarry_cliff(b, (-0.82, 1.15, z0), (3.45, 2.35, 2.95), th["rock"], th["rock2"], th["crystal"], False)
        add_mine_portal(b, (-0.82, -0.02, z0), width=1.42, height=1.70, glow_idx=1)
        add_derrick_crane(b, (1.58, -0.22, z0), height=3.45, arm_len=1.40, rot_z_deg=-26)
        b.add_chibi_wing((1.55, 1.25, z0), (1.78, 1.85, 1.95), th["wall"], th["roof"], "gable", "wood_dark", "stone_mid")
        add_cut_stone_pile(b, (-2.05, -1.72, z0), scale=0.95, rock_sw="stone_light")

    return b.build_object(ground_to_zero=True)


def build_quarry_lv3(var):
    b = Pack2Builder(f"B_StoneQuarry_Lv3_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 3, terrace_sw="stone_warm")
    glow_c = (var == "B")

    if var == "A":
        add_quarry_cliff(b, (-0.95, 1.15, z0), (3.35, 2.40, 3.65), th["rock"], th["rock2"], th["crystal"], glow_c)
        add_mine_portal(b, (-0.95, -0.04, z0), width=1.48, height=1.74, glow_idx=1)
        add_rail_and_minecart(b, (-0.95, -1.32, z0), rail_len=2.25, ore_sw=th["crystal"])
        # 2-story quarry office & ore-sorting cabin on right + derrick crane
        b.add_chibi_wing((1.42, 0.85, z0), (2.15, 2.25, 2.15), th["wall"], th["roof"], "mansard", "wood_dark", "stone_mid")
        b.add_chibi_wing((1.42, 0.85, z0 + 2.10), (1.75, 1.85, 1.45), "cream_wall", th["roof"], "gable", "wood_dark", "stone_mid")
        b.add_arched_door((1.42, 0.85 - 1.12, z0), width=1.08, height=1.60)
        b.add_arched_window((1.42, 0.85 - 0.92, z0 + 2.88), width=0.72, height=0.84)
        add_derrick_crane(b, (-1.92, 1.05, z0 + 2.40), height=2.35, arm_len=1.25, rot_z_deg=24)
        add_cut_stone_pile(b, (1.15, -1.78, z0), scale=0.96, rock_sw=th["rock2"])

    elif var == "B":
        add_quarry_cliff(b, (-0.92, 1.15, z0), (3.40, 2.40, 3.85), th["rock"], th["rock2"], th["crystal"], True)
        add_mine_portal(b, (-0.92, -0.04, z0), width=1.48, height=1.74, glow_idx=2)
        add_rail_and_minecart(b, (-0.92, -1.32, z0), rail_len=2.25, ore_sw=th["crystal"], glow_ore=True)
        b.add_chibi_wing((1.42, 0.82, z0), (2.12, 2.22, 2.15), th["wall"], th["roof"], "mansard", "wood_mid", "stone_light")
        b.add_chibi_wing((1.42, 0.82, z0 + 2.10), (1.68, 1.80, 1.48), "plaza_cream", th["roof"], "dome", "wood_mid", "stone_light")
        b.add_arched_door((1.42, 0.82 - 1.10, z0), width=1.08, height=1.60)
        b.add_round_window((1.42, 0.82 - 0.90, z0 + 2.88), radius=0.32)
        add_cut_stone_pile(b, (1.15, -1.78, z0), scale=0.95, rock_sw=th["rock"])

    elif var == "C":
        add_quarry_cliff(b, (0.95, 1.15, z0), (3.40, 2.40, 3.65), th["rock"], th["rock2"], th["crystal"], False)
        add_mine_portal(b, (0.95, -0.04, z0), width=1.48, height=1.74, glow_idx=1)
        add_rail_and_minecart(b, (0.95, -1.32, z0), rail_len=2.25, ore_sw=th["crystal"])
        b.add_chibi_wing((-1.42, 0.82, z0), (2.15, 2.22, 2.15), th["wall"], th["roof"], "mansard", "wood_mid", "stone_warm")
        b.add_chibi_wing((-1.42, 0.82, z0 + 2.10), (1.72, 1.82, 1.45), "cream_wall", th["roof"], "hip", "wood_mid", "stone_warm")
        b.add_arched_door((-1.42, 0.82 - 1.10, z0), width=1.08, height=1.60)
        b.add_arched_window((-1.42, 0.82 - 0.90, z0 + 2.88), width=0.72, height=0.84)
        add_cut_stone_pile(b, (-1.95, -1.78, z0), scale=0.95, rock_sw=th["rock2"])

    else:  # var == "D"
        add_quarry_cliff(b, (-0.95, 1.15, z0), (3.35, 2.40, 3.65), th["rock"], th["rock2"], th["crystal"], False)
        add_mine_portal(b, (-0.95, -0.04, z0), width=1.48, height=1.74, glow_idx=1)
        add_rail_and_minecart(b, (-0.95, -1.32, z0), rail_len=2.25, ore_sw=th["crystal"])
        b.add_chibi_wing((1.42, 0.85, z0), (2.15, 2.22, 2.15), th["wall"], th["roof"], "mansard", "wood_dark", "stone_mid")
        b.add_chibi_wing((1.42, 0.85, z0 + 2.10), (1.72, 1.80, 1.45), "cream_wall", th["roof"], "gable", "wood_dark", "stone_mid")
        b.add_arched_door((1.42, 0.85 - 1.10, z0), width=1.08, height=1.60)
        add_derrick_crane(b, (1.42, -0.92, z0), height=3.85, arm_len=1.30, rot_z_deg=-35)

    return b.build_object(ground_to_zero=True)


def build_quarry_lv4(var):
    b = Pack2Builder(f"B_StoneQuarry_Lv4_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 4, terrace_sw="stone_warm")
    glow_c = (var == "B")

    if var == "A":
        # GRAND GRANITE QUARRY WORKS — Tall Terraced Cliff + 2-Story Foreman Lodge + Rooftop Derrick + Rail!
        add_quarry_cliff(b, (-0.95, 1.12, z0), (3.45, 2.45, 4.35), th["rock"], th["rock2"], th["crystal"], glow_c)
        add_mine_portal(b, (-0.95, -0.08, z0), width=1.52, height=1.76, glow_idx=1)
        add_rail_and_minecart(b, (-0.95, -1.36, z0), rail_len=2.28, ore_sw=th["crystal"])
        b.add_chibi_wing((1.42, 0.82, z0), (2.22, 2.32, 2.25), th["wall"], th["roof"], "mansard", "wood_dark", "stone_mid")
        top = b.add_chibi_wing((1.42, 0.82, z0 + 2.20), (1.82, 1.92, 1.68), "cream_wall", th["roof"], "gable", "wood_dark", "stone_mid")
        b.add_arched_door((1.42, 0.82 - 1.15, z0), width=1.10, height=1.66)
        b.add_arched_window((1.42, 0.82 - 0.96, z0 + 3.05), width=0.76, height=0.88, has_shutters=True, shutter_sw="roof_sage")
        b.add_chimney((2.05, 1.40, top - 0.12), width=0.52, height=1.35, has_smoke_puff=True)
        add_derrick_crane(b, (-1.85, 1.05, z0 + 3.05), height=2.55, arm_len=1.35, rot_z_deg=24)
        add_cut_stone_pile(b, (1.15, -1.82, z0), scale=1.0, rock_sw=th["rock2"])

    elif var == "B":
        # GRAND AQUA CRYSTAL CAVERN — Towering Glowing Crystal Spire + Domed Geode Survey Lodge!
        add_quarry_cliff(b, (-0.92, 1.12, z0), (3.48, 2.45, 4.55), th["rock"], th["rock2"], th["crystal"], True)
        # Giant crown crystal cluster atop cliff
        b.add_cylinder(0.32, 0.06, 1.45, segs=6, loc=(-0.92, 1.12, z0 + 4.95), rot_deg=(-8, 12, 0), bevel_caps=0.03, swatch="fairy_glow", mat_index=2)
        b.add_cylinder(0.22, 0.04, 1.05, segs=6, loc=(-1.35, 0.98, z0 + 4.70), rot_deg=(12, -22, 0), bevel_caps=0.02, swatch="crystal_cyan")
        add_mine_portal(b, (-0.92, -0.08, z0), width=1.52, height=1.76, glow_idx=2)
        add_rail_and_minecart(b, (-0.92, -1.36, z0), rail_len=2.28, ore_sw=th["crystal"], glow_ore=True)
        b.add_chibi_wing((1.42, 0.82, z0), (2.22, 2.30, 2.25), th["wall"], th["roof"], "mansard", "wood_mid", "stone_light")
        top = b.add_chibi_wing((1.42, 0.82, z0 + 2.20), (1.78, 1.88, 1.65), "plaza_cream", th["roof"], "dome", "wood_mid", "stone_light")
        b.add_arched_door((1.42, 0.82 - 1.14, z0), width=1.10, height=1.66)
        b.add_round_window((1.42, 0.82 - 0.94, z0 + 3.05), radius=0.36)
        b.add_hanging_lantern((0.68, -1.52, z0 + 2.15), chain_len=0.18, glow_idx=2)
        add_cut_stone_pile(b, (1.15, -1.82, z0), scale=0.98, rock_sw=th["rock"])

    elif var == "C":
        # GRAND ROSE-QUARTZ SANDSTONE QUARRY — Pink Crystal Cliff + 2-Story Gem Cutter Hall + Dual Carts!
        add_quarry_cliff(b, (0.95, 1.12, z0), (3.45, 2.45, 4.40), th["rock"], th["rock2"], th["crystal"], False)
        b.add_cylinder(0.28, 0.05, 1.32, segs=6, loc=(0.95, 1.12, z0 + 4.85), rot_deg=(-10, -14, 0), bevel_caps=0.03, swatch="crystal_pink")
        add_mine_portal(b, (0.95, -0.08, z0), width=1.52, height=1.76, glow_idx=1)
        add_rail_and_minecart(b, (0.95, -1.36, z0), rail_len=2.28, ore_sw=th["crystal"])
        b.add_chibi_wing((-1.42, 0.82, z0), (2.22, 2.30, 2.25), th["wall"], th["roof"], "mansard", "wood_mid", "stone_warm")
        top = b.add_chibi_wing((-1.42, 0.82, z0 + 2.20), (1.82, 1.90, 1.68), "cream_wall", th["roof"], "hip", "wood_mid", "stone_warm")
        b.add_arched_door((-1.42, 0.82 - 1.14, z0), width=1.10, height=1.66)
        b.add_arched_window((-1.42, 0.82 - 0.94, z0 + 3.05), width=0.76, height=0.88, has_shutters=True, shutter_sw="sakura_deep")
        add_cut_stone_pile(b, (-2.05, -1.82, z0), scale=1.0, rock_sw=th["rock2"])

    else:  # var == "D"
        # GRAND IRON-DERRICK STONEWORKS — Mossy Quarry Face + Giant Hoist Tower + 2-Story Lodge!
        add_quarry_cliff(b, (-0.95, 1.12, z0), (3.45, 2.45, 4.35), th["rock"], th["rock2"], th["crystal"], False)
        add_mine_portal(b, (-0.95, -0.08, z0), width=1.52, height=1.76, glow_idx=1)
        add_rail_and_minecart(b, (-0.95, -1.36, z0), rail_len=2.28, ore_sw=th["crystal"])
        b.add_chibi_wing((1.42, 0.82, z0), (2.22, 2.30, 2.25), th["wall"], th["roof"], "mansard", "wood_dark", "stone_mid")
        top = b.add_chibi_wing((1.42, 0.82, z0 + 2.20), (1.82, 1.90, 1.68), "cream_wall", th["roof"], "gable", "wood_dark", "stone_mid")
        b.add_arched_door((1.42, 0.82 - 1.14, z0), width=1.10, height=1.66)
        b.add_arched_window((1.42, 0.82 - 0.94, z0 + 3.05), width=0.76, height=0.88, has_shutters=True, shutter_sw="roof_sage")
        add_derrick_crane(b, (1.42, -1.02, z0), height=4.45, arm_len=1.32, rot_z_deg=-32)
        b.add_chimney((2.05, 1.40, top - 0.12), width=0.52, height=1.35, has_smoke_puff=True)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 1.2: Building 16 B_StoneQuarry Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_quarry_lv1, 2: build_quarry_lv2, 3: build_quarry_lv3, 4: build_quarry_lv4}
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

    print(f"[Audit] All 16 B_StoneQuarry verified <= 6x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_StoneQuarry.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_StoneQuarry_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.28 if lv == 1 else (-2.50 if lv <= 3 else -2.62),
        dist_fn=lambda lv: 12.8 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 1.95 + (lv - 1) * 0.48,
    )
    print(f"[Done] 16 B_StoneQuarry Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
