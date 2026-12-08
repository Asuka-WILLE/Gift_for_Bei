"""
Art_Pack2 Batch 3 Building 1 — B_CreamApartment Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 8.0m x 6.0m (4x3 primary 2m grid cells; geometry strictly centered <= 7.96m x 5.96m)
  - Scale: Calibrated for 1.0m Tuanzi residents (arched lobby entrance ~1.65 - 1.76m)
  - Signature silhouette: Storybook French Cream Multi-Unit Apartment with whipped-cream scalloped
    floor cornices, multi-story flower-box balconies with railings, rooftop dormers, cozy multi-room
    warm-glowing windows at night, and a cute ground-floor apartment mailbox bank!
  - Progression:
      Lv1: Cozy 2-story cream duplex apartment + central upper balcony + mailbox bank (~4.6 - 5.0m)
      Lv2: Expanded 2-story twin-balcony flats + side bay wing + roof dormer + garden bench (~5.2 - 5.7m)
      Lv3: 2.5-story French Cream Mansard Residence + twin flower balconies + twin dormers (~6.0 - 6.5m)
      Lv4: Grand 3-story Cream Apartment Mansion + twin rounded corner bays + roof cupola (~7.0 - 7.6m)
  - Variants A / B / C / D:
      A: Vanilla Cream & Peach French Mansard (cream_wall + roof_peach + candy_mint awnings)
      B: Strawberry Macaron & Sakura Residence (wall_peach + sakura_deep + butter_wall awnings)
      C: Pistachio Mint & Slate-Blue Flats (wall_mint + roof_slate + roof_peach awnings)
      D: Buttercream & Lavender Pastel Suites (butter_wall + lavender_purple + sky_pastel awnings)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_cream_apartment.py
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
    "A": {"wall": "cream_wall",  "wall2": "plaza_cream", "roof": "roof_peach",      "awning": "candy_mint",      "rail": "white_clean", "flower": "sakura_pink",  "mail": "sky_pastel"},
    "B": {"wall": "wall_peach",  "wall2": "cream_wall",  "roof": "sakura_deep",     "awning": "sakura_pink",     "rail": "white_clean", "flower": "rose_red",     "mail": "sakura_pink"},
    "C": {"wall": "wall_mint",   "wall2": "cream_wall",  "roof": "roof_slate",      "awning": "roof_peach",      "rail": "white_clean", "flower": "tulip_yellow", "mail": "candy_mint"},
    "D": {"wall": "butter_wall", "wall2": "cream_wall",  "roof": "lavender_purple", "awning": "sky_pastel",      "rail": "white_clean", "flower": "sakura_pink",  "mail": "lavender_purple"},
}


def add_cream_piping_belt(b, loc, width, depth, swatch="white_clean"):
    """Signature whipped-cream scalloped molding band wrapping between apartment floors!"""
    x, y, z = loc
    b.add_rounded_box((width + 0.24, depth + 0.24, 0.16), loc=(x, y, z), bevel=0.05, swatch=swatch)
    # Cute cream bead drops along the front edge
    n_front = max(5, int(round(width / 0.42)))
    for i in range(n_front):
        fx = x - width * 0.46 + (width * 0.92) * (i / max(1, n_front - 1))
        b.add_sphere(0.085, loc=(fx, y - depth * 0.5 - 0.10, z - 0.03), u_segs=8, v_segs=6, swatch=swatch)
    # Side beads
    n_side = max(3, int(round(depth / 0.55)))
    for side in (-1.0, 1.0):
        for i in range(n_side):
            fy = y - depth * 0.42 + (depth * 0.84) * (i / max(1, n_side - 1))
            b.add_sphere(0.08, loc=(x + side * (width * 0.5 + 0.10), fy, z - 0.03), u_segs=8, v_segs=6, swatch=swatch)


def add_apartment_balcony(b, loc, width=1.65, depth=0.62, rail_sw="white_clean",
                          flower_sw="sakura_pink", has_awning=False, awning_sw="candy_mint"):
    """Rounded French cream apartment balcony with balustrade posts & lush flowerbox."""
    x, y, z = loc
    # Balcony floor slab + scalloped corbels
    b.add_rounded_box((width, depth, 0.14), loc=(x, y - depth * 0.46, z), bevel=0.045, swatch="white_clean")
    for cx in (-width * 0.34, width * 0.34):
        b.add_sphere((0.12, 0.16, 0.14), loc=(x + cx, y - depth * 0.28, z - 0.12), u_segs=8, v_segs=6, swatch="plaza_cream")

    # Balustrade top rail & balusters
    rail_z = z + 0.48
    front_y = y - depth * 0.86
    b.add_rounded_box((width + 0.04, 0.09, 0.08), loc=(x, front_y, rail_z), bevel=0.025, swatch=rail_sw)
    for side in (-1.0, 1.0):
        sx = x + side * (width * 0.46)
        b.add_rounded_box((0.08, depth * 0.86, 0.08), loc=(sx, y - depth * 0.44, rail_z), bevel=0.025, swatch=rail_sw)
        b.add_cylinder(0.045, 0.045, 0.44, segs=8, loc=(sx, front_y, z + 0.24), swatch=rail_sw)
        b.add_sphere(0.06, loc=(sx, front_y, rail_z + 0.06), u_segs=8, v_segs=6, swatch=rail_sw)

    n_posts = max(4, int(round(width / 0.30)))
    for i in range(1, n_posts):
        px = x - width * 0.44 + (width * 0.88) * (i / n_posts)
        b.add_cylinder(0.030, 0.030, 0.42, segs=8, loc=(px, front_y, z + 0.24), swatch=rail_sw)

    # Lush front flowerbox hanging from balcony railing
    fb_w = min(width * 0.68, 1.08)
    b.add_rounded_box((fb_w, 0.22, 0.18), loc=(x, front_y - 0.09, z + 0.34), bevel=0.035, swatch="wood_light")
    b.add_rounded_box((fb_w - 0.08, 0.18, 0.12), loc=(x, front_y - 0.09, z + 0.44), bevel=0.04, swatch="pine_mid")
    for ox in (-fb_w * 0.30, 0.0, fb_w * 0.30):
        b.add_sphere(0.095, loc=(x + ox, front_y - 0.12, z + 0.52), u_segs=8, v_segs=6, swatch=flower_sw)

    if has_awning:
        b.add_striped_canopy((x, y - 0.04, z + 1.38), width=width + 0.14, depth=0.68, stripes=5, sw_a=awning_sw)


def add_roof_dormer(b, loc, wall_sw="cream_wall", roof_sw="roof_peach", width=0.96, height=0.98):
    """Cute storybook rooftop dormer window with warm glowing pane & mini gable cap."""
    x, y, z = loc
    b.add_rounded_box((width, 0.82, height), loc=(x, y, z + height * 0.46), bevel=0.08, swatch=wall_sw)
    b.add_arched_window((x, y - 0.41, z + height * 0.46), width=width * 0.64, height=height * 0.66)
    # Mini peaked cream-trimmed dormer roof
    b.add_rounded_box((width + 0.26, 0.96, 0.34), loc=(x, y - 0.02, z + height + 0.08),
                      bevel=0.09, swatch=roof_sw, taper_top=0.28)
    b.add_sphere(0.085, loc=(x, y - 0.42, z + height + 0.26), u_segs=8, v_segs=6, swatch="white_clean")


def add_mailbox_bank(b, loc, accent_sw="sky_pastel"):
    """Cute multi-unit residential mailbox stand near the apartment lobby."""
    x, y, z = loc
    for ox in (-0.28, 0.28):
        b.add_cylinder(0.045, 0.045, 0.84, segs=8, loc=(x + ox, y, z + 0.42), swatch="wood_mid")
    b.add_rounded_box((0.86, 0.34, 0.50), loc=(x, y, z + 0.98), bevel=0.05, swatch="white_clean")
    # 4 little color-coded resident mail slots
    for row_z in (0.86, 1.09):
        for col_x, sw in ((-0.20, accent_sw), (0.20, "sakura_pink")):
            b.add_rounded_box((0.32, 0.08, 0.16), loc=(x + col_x, y - 0.17, z + row_z), bevel=0.02, swatch=sw)
            b.add_rounded_box((0.18, 0.04, 0.03), loc=(x + col_x, y - 0.21, z + row_z + 0.03), bevel=0.01, swatch="wood_dark")
    # Tiny sloped cream cap roof over mailboxes
    b.add_rounded_box((0.98, 0.46, 0.14), loc=(x, y, z + 1.28), bevel=0.045, swatch=accent_sw, taper_top=0.55)


def add_garden_bench(b, loc, rot_z_deg=0.0):
    """Cozy pastel residential courtyard bench."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    for ox in (-0.42, 0.42):
        b.add_rounded_box((0.10, 0.36, 0.34), loc=wpos((ox, 0, 0.17)), rot_deg=(0, 0, rot_z_deg), bevel=0.025, swatch="iron_dark")
    b.add_rounded_box((1.08, 0.38, 0.09), loc=wpos((0, 0, 0.36)), rot_deg=(0, 0, rot_z_deg), bevel=0.025, swatch="wood_light")
    b.add_rounded_box((1.08, 0.09, 0.32), loc=wpos((0, 0.16, 0.56)), rot_deg=(-10, 0, rot_z_deg), bevel=0.025, swatch="wood_light")


def add_cream_cupola(b, loc, roof_sw="roof_peach", scale=1.0):
    """Storybook glazed cream rooftop cupola lantern glowing softly at night."""
    x, y, z = loc
    s = scale
    b.add_cylinder(0.68 * s, 0.64 * s, 0.24 * s, segs=16, loc=(x, y, z + 0.12 * s), bevel_caps=0.04, swatch="white_clean")
    b.add_cylinder(0.56 * s, 0.56 * s, 0.62 * s, segs=12, loc=(x, y, z + 0.54 * s), swatch="window_glow", mat_index=1)
    for i in range(6):
        a = 2.0 * math.pi * i / 6.0
        b.add_cylinder(0.055 * s, 0.055 * s, 0.66 * s, segs=8,
                       loc=(x + math.cos(a) * 0.58 * s, y + math.sin(a) * 0.58 * s, z + 0.54 * s), swatch="white_clean")
    b.add_cylinder(0.76 * s, 0.08 * s, 0.72 * s, segs=16, loc=(x, y, z + 1.18 * s), swatch=roof_sw)
    b.add_sphere(0.13 * s, loc=(x, y, z + 1.58 * s), u_segs=10, v_segs=8, swatch="gold_bell")


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR CREAM APARTMENT (8x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_apartment_lv1(var):
    b = Pack2Builder(f"B_CreamApartment_Lv1_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 1, terrace_sw="stone_warm", has_steps=False)
    rstyle = {"A": "mansard", "B": "hip", "C": "mansard", "D": "gable"}[var]

    # Cozy 2-story cream duplex
    b.add_chibi_wing((0.0, 0.45, z0), (4.65, 2.86, 1.92), th["wall"], th["roof"], "flat_parapet", "white_clean")
    add_cream_piping_belt(b, (0.0, 0.45, z0 + 1.94), 4.65, 2.86)
    top = b.add_chibi_wing((0.0, 0.45, z0 + 1.96), (4.42, 2.74, 1.66), th["wall2"], th["roof"], rstyle, "white_clean")

    # Ground lobby door + side apartment windows
    b.add_arched_door((0.0, 0.45 - 1.43, z0), width=1.14, height=1.64)
    b.add_striped_canopy((0.0, 0.45 - 1.48, z0 + 1.80), width=1.55, depth=0.68, stripes=5, sw_a=th["awning"])
    for sx in (-1.45, 1.45):
        b.add_arched_window((sx, 0.45 - 1.43, z0 + 1.05), width=0.80, height=0.92, has_flowerbox=True, flower_sw=th["flower"])

    # 2nd floor central Juliet balcony + side unit windows
    add_apartment_balcony(b, (0.0, 0.45 - 1.36, z0 + 2.02), width=1.62, depth=0.58,
                          rail_sw=th["rail"], flower_sw=th["flower"])
    b.add_arched_window((0.0, 0.45 - 1.37, z0 + 2.86), width=0.92, height=1.06)
    for sx in (-1.42, 1.42):
        b.add_round_window((sx, 0.45 - 1.37, z0 + 2.82), radius=0.34, has_flowerbox=True, flower_sw=th["flower"])

    # Side & back cozy windows so all 4 views read as lively multi-unit flats
    for side in (-1.0, 1.0):
        b.add_arched_window((side * 2.21, 0.45, z0 + 2.82), width=0.72, height=0.82, rot_z_deg=90.0 * side)
    for sx in (-1.15, 1.15):
        b.add_arched_window((sx, 0.45 + 1.37, z0 + 2.82), width=0.76, height=0.84, rot_z_deg=180.0)

    # Rooftop cozy chimney + mailbox bank + flower tufts
    b.add_chimney((1.45, 0.72, top - 0.40), height=0.95)
    add_mailbox_bank(b, (-2.68, -1.32, z0), accent_sw=th["mail"])
    b.add_flower_tuft((2.70, -1.42, z0), scale=1.35, flower_sw=th["flower"], num_blooms=5)
    return b.build_object(ground_to_zero=True)


def build_apartment_lv2(var):
    b = Pack2Builder(f"B_CreamApartment_Lv2_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 2, terrace_sw="stone_warm")
    rstyle = {"A": "mansard", "B": "hip", "C": "mansard", "D": "gable"}[var]
    flip = 1.0 if var in ("A", "C") else -1.0

    # Main 2-story block + side sun-bay residential wing
    mx = -0.52 * flip
    b.add_chibi_wing((mx, 0.45, z0), (4.68, 2.94, 2.00), th["wall"], th["roof"], "flat_parapet", "white_clean")
    add_cream_piping_belt(b, (mx, 0.45, z0 + 2.02), 4.68, 2.94)
    top = b.add_chibi_wing((mx, 0.45, z0 + 2.04), (4.48, 2.82, 1.72), th["wall2"], th["roof"], rstyle, "white_clean")

    # Side bay wing (2 stories with rounded roof)
    wx = 2.48 * flip
    b.add_chibi_wing((wx, 0.50, z0), (1.72, 2.38, 3.12), th["wall"], th["roof"], "dome", "white_clean")
    add_cream_piping_belt(b, (wx, 0.50, z0 + 2.02), 1.72, 2.38)
    b.add_arched_window((wx, 0.50 - 1.19, z0 + 1.08), width=0.78, height=0.94, has_flowerbox=True, flower_sw=th["flower"])
    b.add_round_window((wx, 0.50 - 1.19, z0 + 2.66), radius=0.36, has_flowerbox=True, flower_sw=th["flower"])

    # Lobby entrance + ground windows
    b.add_arched_door((mx, 0.45 - 1.47, z0), width=1.16, height=1.68)
    b.add_striped_canopy((mx, 0.45 - 1.52, z0 + 1.84), width=1.64, depth=0.74, stripes=5, sw_a=th["awning"])
    for sx in (-1.48, 1.48):
        b.add_arched_window((mx + sx, 0.45 - 1.47, z0 + 1.08), width=0.80, height=0.92, has_flowerbox=True, flower_sw=th["flower"])

    # Twin 2nd-floor flower balconies on main wing + central rooftop dormer!
    for sx in (-1.18, 1.18):
        add_apartment_balcony(b, (mx + sx, 0.45 - 1.40, z0 + 2.10), width=1.48, depth=0.58,
                              rail_sw=th["rail"], flower_sw=th["flower"], has_awning=True, awning_sw=th["awning"])
        b.add_arched_window((mx + sx, 0.45 - 1.41, z0 + 2.94), width=0.82, height=1.00)

    add_roof_dormer(b, (mx, 0.45 - 1.14, top - 1.12), wall_sw=th["wall2"], roof_sw=th["roof"], width=1.02, height=0.94)
    for sx in (-1.20, 1.20):
        b.add_arched_window((mx + sx, 0.45 + 1.41, z0 + 2.92), width=0.80, height=0.88, rot_z_deg=180.0)

    # Courtyard mailbox bank & bench
    add_mailbox_bank(b, (-2.68 * flip, -1.52, z0), accent_sw=th["mail"])
    add_garden_bench(b, (2.38 * flip, -1.62, z0), rot_z_deg=-15.0 * flip)
    b.add_hanging_lantern((mx - 0.92, 0.45 - 1.62, z0 + 1.72), chain_len=0.16, glow_idx=1)
    return b.build_object(ground_to_zero=True)


def build_apartment_lv3(var):
    b = Pack2Builder(f"B_CreamApartment_Lv3_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 3, terrace_sw="stone_warm")
    rstyle = {"A": "mansard", "B": "mansard", "C": "mansard", "D": "hip"}[var]

    # Full 2.5-story symmetrical French Cream Mansard Residence
    b.add_chibi_wing((0.0, 0.42, z0), (5.75, 3.06, 2.08), th["wall"], th["roof"], "flat_parapet", "white_clean")
    add_cream_piping_belt(b, (0.0, 0.42, z0 + 2.10), 5.75, 3.06)
    top = b.add_chibi_wing((0.0, 0.42, z0 + 2.12), (5.52, 2.94, 1.88), th["wall2"], th["roof"], rstyle, "white_clean")

    # Grand central lobby portico with twin warm lanterns
    b.add_arched_door((0.0, 0.42 - 1.53, z0), width=1.24, height=1.74)
    b.add_striped_canopy((0.0, 0.42 - 1.58, z0 + 1.94), width=1.84, depth=0.84, stripes=5, sw_a=th["awning"])
    for side in (-1.0, 1.0):
        b.add_hanging_lantern((side * 1.02, 0.42 - 1.68, z0 + 1.84), chain_len=0.18, glow_idx=1)
        b.add_arched_window((side * 1.82, 0.42 - 1.53, z0 + 1.10), width=0.92, height=1.00,
                            has_flowerbox=True, flower_sw=th["flower"])

    # 2nd Floor: 3 cozy balconies or twin large balconies + central French window
    for side in (-1.0, 1.0):
        add_apartment_balcony(b, (side * 1.72, 0.42 - 1.46, z0 + 2.18), width=1.68, depth=0.62,
                              rail_sw=th["rail"], flower_sw=th["flower"], has_awning=True, awning_sw=th["awning"])
        b.add_arched_window((side * 1.72, 0.42 - 1.47, z0 + 3.08), width=0.88, height=1.06)
    b.add_round_window((0.0, 0.42 - 1.47, z0 + 3.08), radius=0.40, has_flowerbox=True, flower_sw=th["flower"])

    # Twin Mansard rooftop dormers + wrought-iron roof crest + cute cream chimneys
    for side in (-1.0, 1.0):
        add_roof_dormer(b, (side * 1.38, 0.42 - 1.22, top - 1.16), wall_sw=th["wall2"], roof_sw=th["roof"], width=0.98, height=0.94)
        b.add_chimney((side * 2.25, 0.85, top - 0.48), height=0.98)
        b.add_arched_window((side * 2.76, 0.42, z0 + 3.06), width=0.80, height=0.92, rot_z_deg=90.0 * side)
        b.add_arched_window((side * 1.55, 0.42 + 1.47, z0 + 3.06), width=0.84, height=0.92, rot_z_deg=180.0)

    # Rooftop crest finial
    b.add_rounded_box((2.10, 0.08, 0.24), loc=(0.0, 0.42, top + 0.14), bevel=0.02, swatch="white_clean")
    for ox in (-0.80, 0.0, 0.80):
        b.add_sphere(0.09, loc=(ox, 0.42, top + 0.30), u_segs=8, v_segs=6, swatch="gold_bell")

    # Mailbox bank + garden bench + flanking flowers
    add_mailbox_bank(b, (-2.68, -1.62, z0), accent_sw=th["mail"])
    add_garden_bench(b, (2.42, -1.68, z0), rot_z_deg=-18.0)
    b.add_flower_tuft((-1.32, -1.78, z0), scale=1.20, flower_sw=th["flower"], num_blooms=4)
    return b.build_object(ground_to_zero=True)


def build_apartment_lv4(var):
    b = Pack2Builder(f"B_CreamApartment_Lv4_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 4, terrace_sw="stone_warm")

    # GRAND 3-STORY STORYBOOK CREAM APARTMENT MANSION + Twin Rounded Corner Bay Turrets + Glowing Cupola!
    b.add_chibi_wing((0.0, 0.40, z0), (4.65, 3.12, 2.08), th["wall"], th["roof"], "flat_parapet", "white_clean")
    add_cream_piping_belt(b, (0.0, 0.40, z0 + 2.10), 4.65, 3.12)
    b.add_chibi_wing((0.0, 0.40, z0 + 2.12), (4.48, 2.98, 1.82), th["wall2"], th["roof"], "flat_parapet", "white_clean")
    add_cream_piping_belt(b, (0.0, 0.40, z0 + 3.96), 4.48, 2.98)
    top = b.add_chibi_wing((0.0, 0.40, z0 + 3.98), (3.95, 2.66, 1.38), th["wall"], th["roof"], "mansard", "white_clean")

    # Central glowing rooftop cream cupola!
    add_cream_cupola(b, (0.0, 0.40, top - 0.04), roof_sw=th["roof"], scale=1.02)

    # Twin rounded corner apartment bay towers with multi-story windows & conical cream-capped roofs
    for side in (-1.0, 1.0):
        tx = side * 2.86
        b.add_cylinder(0.88, 0.84, 4.95, segs=18, loc=(tx, 0.40, z0 + 2.48), swatch=th["wall2"])
        b.add_torus(0.90, 0.08, major_segs=18, minor_segs=6, loc=(tx, 0.40, z0 + 2.10), swatch="white_clean")
        b.add_torus(0.88, 0.08, major_segs=18, minor_segs=6, loc=(tx, 0.40, z0 + 3.96), swatch="white_clean")
        b.add_cylinder(1.06, 0.08, 1.38, segs=18, loc=(tx, 0.40, z0 + 5.62), swatch=th["roof"])
        b.add_sphere(0.14, loc=(tx, 0.40, z0 + 6.34), u_segs=10, v_segs=8, swatch="gold_bell")
        # 3 floors of warm bay windows on each turret
        for wz in (1.12, 3.00, 4.48):
            b.add_round_window((tx, 0.40 - 0.85, z0 + wz), radius=0.31,
                               has_flowerbox=(wz > 2.0), flower_sw=th["flower"])

    # Grand Lobby Entrance + Striped Canopy + Warm Lanterns
    b.add_arched_door((0.0, 0.40 - 1.56, z0), width=1.24, height=1.74)
    b.add_striped_canopy((0.0, 0.40 - 1.62, z0 + 1.94), width=1.88, depth=0.86, stripes=5, sw_a=th["awning"])
    for side in (-1.0, 1.0):
        b.add_hanging_lantern((side * 1.08, 0.40 - 1.72, z0 + 1.86), chain_len=0.18, glow_idx=1)
        b.add_arched_window((side * 1.48, 0.40 - 1.56, z0 + 1.12), width=0.76, height=0.92,
                            has_flowerbox=True, flower_sw=th["flower"])

    # 2nd Floor: Wide twin cream flower balconies
    for side in (-1.0, 1.0):
        add_apartment_balcony(b, (side * 1.16, 0.40 - 1.48, z0 + 2.18), width=1.56, depth=0.60,
                              rail_sw=th["rail"], flower_sw=th["flower"], has_awning=True, awning_sw=th["awning"])
        b.add_arched_window((side * 1.16, 0.40 - 1.49, z0 + 3.04), width=0.80, height=0.98)

    # 3rd Floor: Central Juliet balcony + twin glowing dormers
    add_apartment_balcony(b, (0.0, 0.40 - 1.32, z0 + 4.02), width=1.64, depth=0.52,
                          rail_sw=th["rail"], flower_sw=th["flower"])
    b.add_arched_window((0.0, 0.40 - 1.33, z0 + 4.68), width=0.86, height=0.90)
    for side in (-1.0, 1.0):
        b.add_round_window((side * 1.24, 0.40 - 1.33, z0 + 4.68), radius=0.30)
        b.add_arched_window((side * 1.22, 0.40 + 1.56, z0 + 1.12), width=0.82, height=0.92, rot_z_deg=180.0)
        b.add_arched_window((side * 1.22, 0.40 + 1.49, z0 + 3.04), width=0.82, height=0.92, rot_z_deg=180.0)
        b.add_round_window((side * 1.08, 0.40 + 1.33, z0 + 4.68), radius=0.30, rot_z_deg=180.0)

    # Courtyard mailbox bank, garden bench & lush flower beds
    add_mailbox_bank(b, (-2.68, -1.68, z0), accent_sw=th["mail"])
    add_garden_bench(b, (2.46, -1.72, z0), rot_z_deg=-18.0)
    for side in (-1.0, 1.0):
        b.add_flower_tuft((side * 1.45, -1.85, z0), scale=1.25, flower_sw=th["flower"], num_blooms=5)
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 3.1: Building 16 B_CreamApartment Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_apartment_lv1, 2: build_apartment_lv2, 3: build_apartment_lv3, 4: build_apartment_lv4}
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

    print(f"[Audit] All 16 B_CreamApartment verified <= 8x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_CreamApartment.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_CreamApartment_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.28 if lv == 1 else (-2.50 if lv <= 3 else -2.68),
        dist_fn=lambda lv: 15.8 + (lv - 1) * 1.25,
        tz_fn=lambda lv: 2.35 + (lv - 1) * 0.62,
    )
    print(f"[Done] 16 B_CreamApartment Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
