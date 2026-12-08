"""
Art_Pack2 Batch 3 Building 2 — B_WarmCanteen Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 8.0m x 8.0m (4x4 primary 2m grid cells; geometry strictly centered <= 7.96m x 7.96m)
  - Scale: Calibrated for 1.0m Tuanzi diners & chefs (warm noren doorway ~1.66 - 1.78m)
  - Signature silhouette: GIANT STEAMING SOUP POT / HEARTY NOODLE BOWL ROOFTOP CROWN with
    golden broth, cute floating egg/dumpling/scallion garnishes, chunky wooden ladle/chopsticks
    & fluffy rising steam clouds! Plus warm noren-curtain entrance, glowing red/gold lanterns,
    side kitchen hearth chimney & outdoor wooden picnic dining tables with soup bowls!
  - Progression:
      Lv1: Cozy neighborhood soup canteen + rooftop steaming soup pot + noren porch + 1 picnic table (~4.4 - 4.8m)
      Lv2: Expanded canteen + side hearth kitchen annex + glowing lantern row + 2 picnic tables (~5.1 - 5.6m)
      Lv3: Two-story Grand Town Dining Hall + upper lantern balcony + covered dining patio (~6.0 - 6.6m)
      Lv4: Festive 2-story Banquet Canteen + twin lantern pavilions + giant soup feast crown (~6.9 - 7.5m)
  - Variants A / B / C / D:
      A: Classic Warm Hearth Canteen (cream_wall + roof_terracotta + awning_red noren & soup pot)
      B: Golden Pumpkin Stew Dining Hall (butter_wall + roof_caramel + pumpkin_orange noren & pot)
      C: Cedar & Sage Noodle Canteen (wall_mint + roof_sage + wheat_gold noren & sage bowl)
      D: Sakura Bento & Sweet Soup Hall (wall_peach + sakura_deep + sakura_pink noren & bowl)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_warm_canteen.py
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
    "A": {"wall": "cream_wall",  "roof": "brick_warm",   "noren": "awning_red",   "pot": "awning_red",   "broth": "wheat_gold",   "lantern": "awning_red",   "flower": "tulip_yellow"},
    "B": {"wall": "butter_wall", "roof": "roof_caramel", "noren": "maple_orange", "pot": "maple_orange", "broth": "tulip_yellow", "lantern": "maple_orange", "flower": "rose_red"},
    "C": {"wall": "wall_mint",   "roof": "roof_sage",    "noren": "roof_sage",    "pot": "roof_slate",   "broth": "wheat_gold",   "lantern": "wheat_gold",   "flower": "sakura_pink"},
    "D": {"wall": "wall_peach",  "roof": "sakura_deep",  "noren": "sakura_pink",  "pot": "sakura_deep",  "broth": "butter_wall",  "lantern": "sakura_pink",  "flower": "tulip_yellow"},
}


def add_giant_soup_pot_crown(b, loc, scale=1.0, pot_sw="awning_red", broth_sw="wheat_gold"):
    """Iconic GIANT Chibi Steaming Soup Pot / Hearty Bowl with broth, egg, dumplings, ladle & steam!"""
    x, y, z = loc
    s = scale
    # Chunky rounded ceramic soup bowl / pot on wooden coaster plinth
    b.add_cylinder(0.68 * s, 0.72 * s, 0.14 * s, segs=20, loc=(x, y, z + 0.07 * s), bevel_caps=0.03, swatch="wood_dark")
    prof = [
        (0.0,       0.12 * s),
        (0.56 * s,  0.12 * s),
        (0.84 * s,  0.46 * s),
        (0.92 * s,  0.88 * s),
        (0.82 * s,  0.96 * s),
        (0.0,       0.92 * s),
    ]
    b.add_lathe(prof, segs=24, loc=(x, y, z), swatch=pot_sw)
    # Creamy bowl rim + decorative side handles
    b.add_torus(0.86 * s, 0.075 * s, major_segs=24, minor_segs=6, loc=(x, y, z + 0.92 * s), swatch="white_clean")
    for side in (-1.0, 1.0):
        b.add_torus(0.16 * s, 0.055 * s, major_segs=12, minor_segs=6,
                    loc=(x + side * 0.94 * s, y, z + 0.64 * s), rot_deg=(90, 0, 0), swatch="cream_wall")
    # Rich golden broth surface
    b.add_cylinder(0.78 * s, 0.78 * s, 0.08 * s, segs=20, loc=(x, y, z + 0.88 * s), swatch=broth_sw)
    # Cute hearty toppings: 2 plump white dumplings, half boiled egg, green onion rings!
    for ox, oy in ((-0.26 * s, -0.18 * s), (0.28 * s, -0.14 * s)):
        b.add_sphere((0.18 * s, 0.14 * s, 0.11 * s), loc=(x + ox, y + oy, z + 0.96 * s),
                     u_segs=10, v_segs=8, swatch="white_clean")
    # Boiled egg (white + golden yolk)
    b.add_sphere((0.18 * s, 0.22 * s, 0.07 * s), loc=(x - 0.04 * s, y + 0.24 * s, z + 0.94 * s),
                 u_segs=10, v_segs=6, swatch="white_clean")
    b.add_sphere((0.10 * s, 0.11 * s, 0.06 * s), loc=(x - 0.04 * s, y + 0.24 * s, z + 0.99 * s),
                 u_segs=8, v_segs=6, swatch="maple_orange")
    # Fresh green scallion veggies
    for ox, oy in ((-0.34 * s, 0.14 * s), (0.16 * s, 0.26 * s), (0.04 * s, -0.32 * s)):
        b.add_sphere((0.11 * s, 0.11 * s, 0.06 * s), loc=(x + ox, y + oy, z + 0.95 * s),
                     u_segs=8, v_segs=6, swatch="sprout_green")

    # Giant wooden ladle resting across the soup pot
    b.add_capsule((x + 0.18 * s, y - 0.10 * s, z + 0.94 * s), (x + 0.96 * s, y - 0.26 * s, z + 1.56 * s),
                  0.065 * s, 0.055 * s, segs=10, swatch="wood_light")
    b.add_sphere(0.10 * s, loc=(x + 0.96 * s, y - 0.26 * s, z + 1.56 * s), u_segs=8, v_segs=6, swatch="wood_mid")

    # Fluffy joyful steam puffs rising above the warm broth!
    steam_puffs = [
        (-0.22 * s, -0.05 * s, 1.32 * s, 0.20 * s),
        (-0.10 * s,  0.04 * s, 1.64 * s, 0.25 * s),
        ( 0.18 * s,  0.02 * s, 1.44 * s, 0.18 * s),
        ( 0.05 * s, -0.04 * s, 1.98 * s, 0.22 * s),
    ]
    for sx, sy, sz, sr in steam_puffs:
        b.add_sphere(sr, loc=(x + sx, y + sy, z + sz), u_segs=10, v_segs=8, swatch="white_clean")


def add_noren_porch(b, loc, width=2.20, noren_sw="awning_red", lantern_sw="awning_red"):
    """Warm Japanese/storybook canteen timber porch with split noren fabric flaps & glowing lanterns."""
    x, y, z = loc
    # Timber porch posts & canopy eaves
    for side in (-1.0, 1.0):
        b.add_cylinder(0.08, 0.075, 2.08, segs=10, loc=(x + side * (width * 0.48), y - 0.52, z + 1.04), swatch="wood_mid")
    b.add_rounded_box((width + 0.36, 0.96, 0.20), loc=(x, y - 0.36, z + 2.12),
                      rot_deg=(16, 0, 0), bevel=0.06, swatch="wood_dark")
    # 4 cute split noren curtain flaps across the porch beam
    n_flaps = 4
    fw = (width - 0.24) / n_flaps
    for i in range(n_flaps):
        fx = x - (width - 0.24) * 0.5 + (i + 0.5) * fw
        b.add_rounded_box((fw * 0.86, 0.06, 0.44), loc=(fx, y - 0.56, z + 1.76), bevel=0.02, swatch=noren_sw)
        b.add_sphere((0.08, 0.03, 0.08), loc=(fx, y - 0.59, z + 1.76), u_segs=8, v_segs=6, swatch="white_clean")
    # Flanking warm glowing paper lanterns!
    for side in (-1.0, 1.0):
        lx = x + side * (width * 0.48)
        ly = y - 0.64
        b.add_cylinder(0.02, 0.02, 0.16, segs=6, loc=(lx, ly, z + 1.88), swatch="iron_dark")
        b.add_sphere((0.15, 0.15, 0.21), loc=(lx, ly, z + 1.66), u_segs=12, v_segs=8, swatch="window_glow", mat_index=1)
        b.add_cylinder(0.09, 0.09, 0.05, segs=10, loc=(lx, ly, z + 1.85), swatch=lantern_sw)
        b.add_cylinder(0.09, 0.09, 0.05, segs=10, loc=(lx, ly, z + 1.47), swatch=lantern_sw)


def add_picnic_dining_table(b, loc, pot_sw="awning_red", scale=1.0):
    """Outdoor wooden picnic dining table with two benches & steaming soup bowls on top."""
    x, y, z = loc
    s = scale
    # Table legs & wide warm tabletop
    for ox in (-0.54 * s, 0.54 * s):
        b.add_rounded_box((0.12 * s, 0.68 * s, 0.56 * s), loc=(x + ox, y, z + 0.28 * s), bevel=0.03, swatch="wood_mid")
    b.add_rounded_box((1.46 * s, 0.78 * s, 0.11 * s), loc=(x, y, z + 0.58 * s), bevel=0.035, swatch="wood_light")
    # Front & back benches
    for side in (-1.0, 1.0):
        by = y + side * 0.62 * s
        for ox in (-0.48 * s, 0.48 * s):
            b.add_rounded_box((0.10 * s, 0.24 * s, 0.34 * s), loc=(x + ox, by, z + 0.17 * s), bevel=0.02, swatch="wood_mid")
        b.add_rounded_box((1.34 * s, 0.30 * s, 0.08 * s), loc=(x, by, z + 0.36 * s), bevel=0.025, swatch="wood_light")
    # Cute soup bowls & shared hotpot on the table!
    b.add_cylinder(0.16 * s, 0.20 * s, 0.14 * s, segs=12, loc=(x, y, z + 0.70 * s), bevel_caps=0.02, swatch=pot_sw)
    b.add_cylinder(0.15 * s, 0.15 * s, 0.03 * s, segs=12, loc=(x, y, z + 0.78 * s), swatch="wheat_gold")
    for ox in (-0.44 * s, 0.44 * s):
        b.add_cylinder(0.08 * s, 0.11 * s, 0.09 * s, segs=10, loc=(x + ox, y - 0.14 * s, z + 0.68 * s), swatch="white_clean")
        b.add_cylinder(0.08 * s, 0.11 * s, 0.09 * s, segs=10, loc=(x + ox, y + 0.14 * s, z + 0.68 * s), swatch="sakura_pink")


def add_hearth_chimney(b, loc, height=2.2):
    """Cozy stone kitchen hearth chimney puffing cheerful steam clouds."""
    x, y, z = loc
    b.add_rounded_box((0.76, 0.76, height), loc=(x, y, z + height * 0.5), bevel=0.10, swatch="stone_warm", taper_top=0.84)
    b.add_rounded_box((0.86, 0.86, 0.18), loc=(x, y, z + height + 0.06), bevel=0.05, swatch="wood_dark")
    b.add_sphere(0.22, loc=(x, y, z + height + 0.44), u_segs=10, v_segs=8, swatch="white_clean")
    b.add_sphere(0.16, loc=(x + 0.18, y + 0.06, z + height + 0.74), u_segs=8, v_segs=6, swatch="white_clean")


def add_glowing_lantern_string(b, p1, p2, count=5):
    """Festive fairy-glow lantern festoon draped across the canteen dining courtyard."""
    for i in range(count):
        t = (i + 0.5) / count
        lx = p1[0] + (p2[0] - p1[0]) * t
        ly = p1[1] + (p2[1] - p1[1]) * t
        sag = -0.32 * math.sin(math.pi * t)
        lz = p1[2] + (p2[2] - p1[2]) * t + sag
        b.add_sphere(0.115, loc=(lx, ly, lz), u_segs=10, v_segs=8, swatch="fairy_glow", mat_index=2)
    b.add_capsule(p1, p2, 0.018, 0.018, segs=6, swatch="iron_dark")


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR WARM CANTEEN (8x8m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_canteen_lv1(var):
    b = Pack2Builder(f"B_WarmCanteen_Lv1_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 4, 1, terrace_sw="stone_warm", has_steps=False)
    rstyle = {"A": "gable", "B": "hip", "C": "gable", "D": "hip"}[var]

    # Cozy single-story neighborhood soup canteen
    top = b.add_chibi_wing((0.0, 0.78, z0), (4.85, 3.25, 2.28), th["wall"], th["roof"], rstyle, "wood_mid")
    add_giant_soup_pot_crown(b, (0.0, 0.78, top - 0.10), scale=0.88, pot_sw=th["pot"], broth_sw=th["broth"])
    add_hearth_chimney(b, (-2.55, 1.35, z0), height=3.15)

    # Noren entrance + glowing dining windows
    b.add_arched_door((0.0, 0.78 - 1.62, z0), width=1.22, height=1.68)
    add_noren_porch(b, (0.0, 0.78 - 1.62, z0), width=2.06, noren_sw=th["noren"], lantern_sw=th["lantern"])
    for side in (-1.0, 1.0):
        b.add_tall_shop_window((side * 1.64, 0.78 - 1.62, z0 + 1.18), width=1.08, height=1.04)
        b.add_arched_window((side * 2.42, 0.78, z0 + 1.20), width=0.88, height=0.92, rot_z_deg=90.0 * side)

    # Front picnic dining table + menu board + flowers
    add_picnic_dining_table(b, (-1.65, -2.18, z0), pot_sw=th["pot"], scale=0.92)
    b.add_flower_tuft((2.38, -2.18, z0), scale=1.35, flower_sw=th["flower"], num_blooms=5)
    b.add_flower_tuft((1.72, -2.55, z0), scale=1.15, flower_sw="sakura_pink", num_blooms=4)
    return b.build_object(ground_to_zero=True)


def build_canteen_lv2(var):
    b = Pack2Builder(f"B_WarmCanteen_Lv2_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 4, 2, terrace_sw="stone_warm")
    rstyle = {"A": "gable", "B": "hip", "C": "gable", "D": "hip"}[var]
    flip = 1.0 if var in ("A", "C") else -1.0

    # Main dining hall + side hearth kitchen annex
    mx = -0.58 * flip
    top = b.add_chibi_wing((mx, 0.76, z0), (4.85, 3.35, 2.42), th["wall"], th["roof"], rstyle, "wood_mid")
    add_giant_soup_pot_crown(b, (mx, 0.76, top - 0.10), scale=1.02, pot_sw=th["pot"], broth_sw=th["broth"])

    # Side kitchen wing with big hearth chimney
    kx = 2.46 * flip
    b.add_chibi_wing((kx, 0.92, z0), (1.82, 2.55, 2.02), "cream_wall", th["roof"], "hip", "wood_mid")
    add_hearth_chimney(b, (kx + 0.42 * flip, 1.48, z0 + 1.55), height=2.25)
    b.add_round_window((kx, 0.92 - 1.28, z0 + 1.12), radius=0.36, has_flowerbox=True, flower_sw=th["flower"])

    # Noren entrance + wide warm glowing windows
    b.add_arched_door((mx, 0.76 - 1.67, z0), width=1.24, height=1.70)
    add_noren_porch(b, (mx, 0.76 - 1.67, z0), width=2.20, noren_sw=th["noren"], lantern_sw=th["lantern"])
    for side in (-1.0, 1.0):
        b.add_tall_shop_window((mx + side * 1.68, 0.76 - 1.67, z0 + 1.22), width=1.12, height=1.08)

    # Two outdoor picnic dining tables in the generous 8x8m courtyard!
    add_picnic_dining_table(b, (-1.92, -2.18, z0), pot_sw=th["pot"], scale=0.92)
    add_picnic_dining_table(b, ( 1.92, -2.18, z0), pot_sw=th["pot"], scale=0.92)
    b.add_flower_tuft((0.0, -2.75, z0), scale=1.20, flower_sw=th["flower"], num_blooms=4)
    return b.build_object(ground_to_zero=True)


def build_canteen_lv3(var):
    b = Pack2Builder(f"B_WarmCanteen_Lv3_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 4, 3, terrace_sw="stone_warm")
    rstyle = {"A": "gable", "B": "hip", "C": "gable", "D": "hip"}[var]

    # Two-Story Grand Town Dining Hall with compact 1st-floor timber eave & steaming pot crown
    b.add_chibi_wing((0.0, 0.80, z0), (5.68, 3.65, 2.38), th["wall"], th["roof"], "flat_parapet", "wood_mid")
    b.add_rounded_box((6.16, 4.18, 0.44), loc=(0.0, 0.80, z0 + 2.48), bevel=0.12, swatch=th["roof"], taper_top=0.82)
    top = b.add_chibi_wing((0.0, 0.80, z0 + 2.62), (4.35, 2.86, 1.76), "cream_wall", th["roof"], rstyle, "wood_mid")
    add_giant_soup_pot_crown(b, (0.0, 0.80, top - 0.08), scale=1.16, pot_sw=th["pot"], broth_sw=th["broth"])
    add_hearth_chimney(b, (-2.88, 1.50, z0), height=4.45)

    # Grand Noren Entrance + Wide Glowing Dining Hall Windows
    b.add_arched_door((0.0, 0.80 - 1.82, z0), width=1.28, height=1.74)
    add_noren_porch(b, (0.0, 0.80 - 1.82, z0), width=2.36, noren_sw=th["noren"], lantern_sw=th["lantern"])
    for side in (-1.0, 1.0):
        b.add_tall_shop_window((side * 1.92, 0.80 - 1.82, z0 + 1.24), width=1.34, height=1.14)
        b.add_striped_canopy((side * 1.92, 0.80 - 1.88, z0 + 2.10), width=1.60, depth=0.76, stripes=5, sw_a=th["noren"])
        b.add_arched_window((side * 1.24, 0.80 - 1.43, z0 + 3.52), width=0.86, height=0.96,
                            has_flowerbox=True, flower_sw=th["flower"])
        b.add_tall_shop_window((side * 2.84, 0.80, z0 + 1.24), width=1.36, height=1.08, rot_z_deg=90.0 * side)
        b.add_arched_window((side * 1.32, 0.80 + 1.82, z0 + 1.24), width=0.92, height=0.96, rot_z_deg=180.0)
        b.add_arched_window((side * 1.32, 0.80 + 1.43, z0 + 3.50), width=0.88, height=0.92, rot_z_deg=180.0)
    b.add_round_window((0.0, 0.80 - 1.43, z0 + 3.54), radius=0.38)

    # Festive Courtyard Posts + Glowing Fairy Lantern Strings over Twin Picnic Tables!
    for side in (-1.0, 1.0):
        px = side * 3.15
        b.add_cylinder(0.08, 0.075, 2.55, segs=10, loc=(px, -2.72, z0 + 1.28), swatch="wood_mid")
        b.add_sphere(0.14, loc=(px, -2.72, z0 + 2.60), u_segs=10, v_segs=8, swatch="window_glow", mat_index=1)
        add_glowing_lantern_string(b, (px, -2.72, z0 + 2.45), (side * 2.45, -1.02, z0 + 2.45), count=4)
    add_glowing_lantern_string(b, (-3.15, -2.72, z0 + 2.45), (3.15, -2.72, z0 + 2.45), count=7)

    add_picnic_dining_table(b, (-1.95, -2.22, z0), pot_sw=th["pot"], scale=0.94)
    add_picnic_dining_table(b, ( 1.95, -2.22, z0), pot_sw=th["pot"], scale=0.94)
    return b.build_object(ground_to_zero=True)


def build_canteen_lv4(var):
    b = Pack2Builder(f"B_WarmCanteen_Lv4_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 4, 4, terrace_sw="stone_warm")
    rstyle = {"A": "gable", "B": "hip", "C": "gable", "D": "hip"}[var]

    # GRAND FESTIVE 2-STORY LANTERN BANQUET CANTEEN — Twin Side Pavilions + Giant Feast Soup Crown!
    b.add_chibi_wing((0.0, 0.82, z0), (4.85, 3.65, 2.48), th["wall"], th["roof"], "flat_parapet", "wood_mid")
    b.add_rounded_box((5.28, 4.16, 0.44), loc=(0.0, 0.82, z0 + 2.58), bevel=0.12, swatch=th["roof"], taper_top=0.82)
    top = b.add_chibi_wing((0.0, 0.82, z0 + 2.72), (3.95, 2.88, 1.88), "cream_wall", th["roof"], rstyle, "wood_mid")
    add_giant_soup_pot_crown(b, (0.0, 0.82, top - 0.08), scale=1.32, pot_sw=th["pot"], broth_sw=th["broth"])

    # Twin Flanking Lantern Dining Pavilions + Kitchen Hearth Chimney
    for side in (-1.0, 1.0):
        px = side * 2.90
        b.add_chibi_wing((px, 0.82, z0), (1.58, 2.95, 3.35), "cream_wall", th["roof"], "hip", "wood_mid")
        b.add_tall_shop_window((px, 0.82 - 1.48, z0 + 1.24), width=1.02, height=1.10)
        b.add_round_window((px, 0.82 - 1.48, z0 + 2.68), radius=0.34, has_flowerbox=True, flower_sw=th["flower"])
        # Warm rooftop finial lantern on each pavilion
        b.add_sphere(0.18, loc=(px, 0.82, z0 + 4.82), u_segs=10, v_segs=8, swatch="window_glow", mat_index=1)
        b.add_hanging_lantern((px, 0.82 - 1.66, z0 + 2.10), chain_len=0.20, glow_idx=1)

    add_hearth_chimney(b, (-2.65, 2.42, z0), height=5.10)
    add_hearth_chimney(b, ( 2.65, 2.42, z0), height=4.65)

    # Grand Glowing Noren Entrance + 2nd-floor Dining Windows
    b.add_arched_door((0.0, 0.82 - 1.82, z0), width=1.32, height=1.78)
    add_noren_porch(b, (0.0, 0.82 - 1.82, z0), width=2.48, noren_sw=th["noren"], lantern_sw=th["lantern"])
    for side in (-1.0, 1.0):
        b.add_arched_window((side * 1.15, 0.82 - 1.44, z0 + 3.68), width=0.86, height=0.98,
                            has_flowerbox=True, flower_sw=th["flower"])
        b.add_arched_window((side * 1.15, 0.82 + 1.82, z0 + 1.24), width=0.92, height=0.96, rot_z_deg=180.0)
        b.add_arched_window((side * 1.15, 0.82 + 1.44, z0 + 3.66), width=0.88, height=0.96, rot_z_deg=180.0)
    b.add_round_window((0.0, 0.82 - 1.44, z0 + 3.70), radius=0.38)

    # Grand Festive Lantern Courtyard Canopy over Twin Outdoor Banquet Tables!
    for side in (-1.0, 1.0):
        lx = side * 3.22
        b.add_cylinder(0.085, 0.08, 2.68, segs=10, loc=(lx, -2.85, z0 + 1.34), swatch="wood_mid")
        b.add_sphere(0.15, loc=(lx, -2.85, z0 + 2.74), u_segs=10, v_segs=8, swatch="window_glow", mat_index=1)
        add_glowing_lantern_string(b, (lx, -2.85, z0 + 2.58), (side * 2.85, -0.82, z0 + 2.58), count=5)
    add_glowing_lantern_string(b, (-3.22, -2.85, z0 + 2.58), (3.22, -2.85, z0 + 2.58), count=7)
    add_glowing_lantern_string(b, (-2.85, -1.55, z0 + 2.52), (2.85, -1.55, z0 + 2.52), count=6)

    add_picnic_dining_table(b, (-1.96, -2.25, z0), pot_sw=th["pot"], scale=0.95)
    add_picnic_dining_table(b, ( 1.96, -2.25, z0), pot_sw=th["pot"], scale=0.95)
    for side in (-1.0, 1.0):
        b.add_flower_tuft((side * 3.28, -1.82, z0), scale=1.22, flower_sw=th["flower"], num_blooms=4)
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 3.2: Building 16 B_WarmCanteen Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_canteen_lv1, 2: build_canteen_lv2, 3: build_canteen_lv3, 4: build_canteen_lv4}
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

    print(f"[Audit] All 16 B_WarmCanteen verified <= 8x8m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_WarmCanteen.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_WarmCanteen_16Matrix.png",
        tuanzi_y_fn=lambda lv: -3.28 if lv == 1 else (-3.45 if lv <= 3 else -3.55),
        dist_fn=lambda lv: 16.5 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 2.15 + (lv - 1) * 0.55,
    )
    print(f"[Done] 16 B_WarmCanteen Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
