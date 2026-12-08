"""
Art_Pack2 Pilot Building 1 — B_ResearchInstitute Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 8.0m x 6.0m (4x3 primary 2m grid cells; geometry strictly centered <= 7.94m x 5.94m)
  - Doorway scale: Calibrated for 1.0m Tuanzi (door ~1.64 - 1.76m)
  - Signature silhouette: Observatory telescope dome, glowing mint FairyGlow alchemy flasks,
    brass clockwork gears, solar orrery finials & blueprint notice stands!
  - Progression:
      Lv1: Cozy single-story researcher workshop + mini telescope/flask bench + blueprint board (~3.9 - 4.4m)
      Lv2: Expanded study hall + side observatory turret / glowing alchemy bay + patio garden (~4.8 - 5.4m)
      Lv3: Two-story research institute with rooftop dome/clockwork/greenhouse + dual lighting (~5.8 - 6.4m)
      Lv4: Grand fairytale Tuanzi Academy Palace filling 8x6m plot + twin towers, orrery & terrace (~6.8 - 7.6m)
  - Variants A / B / C / D:
      A: Sky-Slate Astronomy Observatory (slate dome + brass telescope + solar orrery)
      B: Mint Alchemy & Potion Academy (teal alembic dome + glowing FairyGlow flask tower + copper coils)
      C: Lavender Clockwork Invention Hall (lavender gables + giant brass cogwheels + glowing dial turret)
      D: Berry-Peach Botanical Starlight Lab (berry dome + glowing skylight conservatory + flora samples)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_research_institute.py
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
    render_4views_sheet,
    render_16matrix_sheet,
)

THEMES = {
    "A": {"wall": "cream_wall", "roof": "roof_slate",      "accent": "sky_pastel",      "trim": "wood_mid",  "metal": "copper_warm", "flower": "sky_pastel",      "glow_idx": 1},
    "B": {"wall": "wall_mint",  "roof": "mushroom_teal",   "accent": "candy_mint",      "trim": "wood_dark", "metal": "copper_warm", "flower": "tulip_yellow",    "glow_idx": 2},
    "C": {"wall": "cream_wall", "roof": "lavender_purple", "accent": "roof_slate",      "trim": "wood_mid",  "metal": "gold_bell",   "flower": "lavender_purple", "glow_idx": 1},
    "D": {"wall": "wall_peach", "roof": "mushroom_berry",  "accent": "roof_peach",      "trim": "wood_mid",  "metal": "copper_warm", "flower": "sakura_pink",     "glow_idx": 2},
}


def add_observatory_dome(b, loc, radius=1.18, drum_h=1.20, wall_sw="cream_wall",
                         dome_sw="roof_slate", metal_sw="copper_warm", tel_yaw_deg=-26.0, has_telescope=True):
    """Storybook cylindrical observatory turret topped with a rotating dome & brass telescope."""
    cx, cy, z = loc
    b.add_cylinder(radius * 1.08, radius * 1.04, 0.24, segs=22, loc=(cx, cy, z + 0.12), bevel_caps=0.04, swatch="stone_light")
    b.add_cylinder(radius, radius * 0.98, drum_h, segs=22, loc=(cx, cy, z + 0.20 + drum_h * 0.5), bevel_caps=0.04, swatch=wall_sw)
    rim_z = z + 0.20 + drum_h
    b.add_torus(radius * 1.04, 0.09, major_segs=24, minor_segs=8, loc=(cx, cy, rim_z), swatch=metal_sw)

    # Cozy glowing portholes facing front/sides
    if drum_h >= 0.85:
        for yaw in (-28.0, 28.0):
            ang = math.radians(yaw)
            px = cx + math.sin(ang) * radius * 0.96
            py = cy - math.cos(ang) * radius * 0.96
            b.add_round_window((px, py, z + 0.22 + drum_h * 0.52), radius=0.25, rot_z_deg=yaw, has_mullions=True)

    # Plump dome hemisphere
    dome_h = radius * 1.05
    prof = [
        (0.0,           rim_z + 0.04),
        (radius * 1.06, rim_z),
        (radius * 1.08, rim_z + dome_h * 0.16),
        (radius * 0.92, rim_z + dome_h * 0.50),
        (radius * 0.56, rim_z + dome_h * 0.82),
        (0.0,           rim_z + dome_h),
    ]
    b.add_lathe(prof, segs=24, loc=(cx, cy, 0), swatch=dome_sw)
    b.add_sphere(0.14, loc=(cx, cy, rim_z + dome_h + 0.06), u_segs=10, v_segs=8, swatch="gold_bell")

    if has_telescope:
        # Brass/slate telescope protruding proudly from dome slit!
        ang = math.radians(tel_yaw_deg)
        dx, dy = math.sin(ang), -math.cos(ang)
        p_in = (cx + dx * radius * 0.25, cy + dy * radius * 0.25, rim_z + dome_h * 0.36)
        p_out = (cx + dx * (radius * 1.48), cy + dy * (radius * 1.48), rim_z + dome_h * 0.86)
        b.add_capsule(p_in, p_out, radius * 0.24, radius * 0.30, segs=14, swatch=metal_sw)
        # Golden rim & crystal lens at telescope tip
        b.add_sphere(radius * 0.27, loc=p_out, u_segs=12, v_segs=8, swatch="sky_pastel")
        b.add_torus(radius * 0.29, 0.04, major_segs=16, minor_segs=6, loc=p_out,
                    rot_deg=(58, 0, tel_yaw_deg), swatch="gold_bell")

    return rim_z + dome_h


def add_alchemy_flask_tower(b, loc, scale=1.0, glow_idx=2, cap_sw="mushroom_teal"):
    """Giant glowing round-bottom alchemy flask / alembic condenser tower!"""
    x, y, z = loc
    s = scale
    b.add_cylinder(0.68 * s, 0.62 * s, 0.48 * s, segs=18, loc=(x, y, z + 0.24 * s), bevel_caps=0.05, swatch="stone_mid")
    b.add_torus(0.64 * s, 0.07 * s, major_segs=18, minor_segs=6, loc=(x, y, z + 0.48 * s), swatch="copper_warm")
    glow_sw = "fairy_glow" if glow_idx == 2 else "window_glow"
    b.add_sphere((0.62 * s, 0.62 * s, 0.56 * s), loc=(x, y, z + 0.96 * s), u_segs=18, v_segs=12,
                 swatch=glow_sw, mat_index=glow_idx)
    b.add_cylinder(0.24 * s, 0.26 * s, 0.55 * s, segs=14, loc=(x, y, z + 1.62 * s), bevel_caps=0.03,
                   swatch=glow_sw, mat_index=glow_idx)
    b.add_torus(0.28 * s, 0.06 * s, major_segs=16, minor_segs=6, loc=(x, y, z + 1.88 * s), swatch="copper_warm")
    # Cute cork / dome cap
    b.add_cylinder(0.24 * s, 0.06 * s, 0.28 * s, segs=14, loc=(x, y, z + 2.04 * s), bevel_caps=0.03, swatch=cap_sw)
    # Coiled copper condenser tube looping on front
    b.add_bezier_tube((x - 0.50 * s, y - 0.35 * s, z + 0.90 * s),
                      (x - 0.72 * s, y - 0.60 * s, z + 1.35 * s),
                      (x - 0.22 * s, y - 0.22 * s, z + 1.68 * s),
                      0.055 * s, 0.045 * s, steps=10, segs=8, swatch="copper_warm")


def add_brass_gear_emblem(b, loc, radius=0.45, teeth=8, rot_z_deg=0.0, swatch="gold_bell"):
    """Chunky rounded clockwork gear emblem mounted facing -Y (rotated by rot_z_deg)."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_torus(radius * 0.78, radius * 0.16, major_segs=18, minor_segs=6, loc=loc,
                rot_deg=(90, 0, rot_z_deg), swatch=swatch)
    b.add_cylinder(radius * 0.30, radius * 0.30, radius * 0.24, segs=12, loc=loc,
                   rot_deg=(90, 0, rot_z_deg), bevel_caps=0.02, swatch="copper_warm")
    for i in range(teeth):
        a = 2.0 * math.pi * i / teeth
        tx, tz = math.cos(a) * radius * 0.98, math.sin(a) * radius * 0.98
        b.add_rounded_box((radius * 0.24, radius * 0.20, radius * 0.24),
                          loc=wpos((tx, 0, tz)), rot_deg=(0, math.degrees(a), rot_z_deg),
                          bevel=0.02, swatch=swatch)


def add_solar_orrery(b, loc, scale=1.0):
    """Whimsical rooftop astronomical orrery spire with golden rings and pastel moons."""
    x, y, z = loc
    s = scale
    b.add_capsule((x, y, z), (x, y, z + 0.95 * s), 0.05 * s, 0.04 * s, segs=8, swatch="copper_warm")
    b.add_sphere(0.18 * s, loc=(x, y, z + 0.62 * s), u_segs=12, v_segs=8, swatch="window_glow", mat_index=1)
    b.add_torus(0.42 * s, 0.032 * s, major_segs=20, minor_segs=6, loc=(x, y, z + 0.62 * s),
                rot_deg=(28, 18, 0), swatch="gold_bell")
    b.add_torus(0.56 * s, 0.028 * s, major_segs=20, minor_segs=6, loc=(x, y, z + 0.62 * s),
                rot_deg=(-32, -22, 15), swatch="copper_warm")
    b.add_sphere(0.095 * s, loc=(x + 0.42 * s, y - 0.12 * s, z + 0.78 * s), u_segs=8, v_segs=6, swatch="sky_pastel")
    b.add_sphere(0.08 * s, loc=(x - 0.46 * s, y + 0.18 * s, z + 0.46 * s), u_segs=8, v_segs=6, swatch="sakura_pink")


def add_blueprint_board(b, loc, rot_z_deg=20.0, board_sw="postman_blue"):
    """Outdoor research blueprint & diagram stand sized for 1.0m Tuanzis."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    for sx in (-0.48, 0.48):
        b.add_capsule(wpos((sx, 0, 0.0)), wpos((sx, 0, 1.56)), 0.055, 0.048, segs=8, swatch="wood_dark")
    b.add_rounded_box((1.22, 0.12, 0.84), loc=wpos((0, 0, 1.15)), rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch="wood_mid")
    b.add_rounded_box((1.04, 0.08, 0.68), loc=wpos((0, -0.04, 1.15)), rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch=board_sw)
    # Crisp schematic lines & golden pins on blueprint
    b.add_rounded_box((0.52, 0.04, 0.04), loc=wpos((-0.14, -0.09, 1.28)), rot_deg=(0, 0, rot_z_deg), bevel=0.01, swatch="white_clean")
    b.add_rounded_box((0.40, 0.04, 0.04), loc=wpos((-0.20, -0.09, 1.16)), rot_deg=(0, 0, rot_z_deg), bevel=0.01, swatch="white_clean")
    b.add_torus(0.14, 0.025, major_segs=14, minor_segs=6, loc=wpos((0.26, -0.09, 1.10)), rot_deg=(90, 0, rot_z_deg), swatch="white_clean")


def add_bench_flask_props(b, loc, rot_z_deg=0.0, glow_idx=2):
    """Outdoor lab bench with glowing potion bottles & magnifying crystal."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((1.15, 0.56, 0.52), loc=wpos((0, 0, 0.26)), rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch="wood_mid")
    b.add_rounded_box((1.26, 0.66, 0.10), loc=wpos((0, 0, 0.54)), rot_deg=(0, 0, rot_z_deg), bevel=0.03, swatch="wood_light")
    sw = "fairy_glow" if glow_idx == 2 else "window_glow"
    for ox, r, h, g in ((-0.32, 0.13, 0.28, glow_idx), (0.0, 0.15, 0.34, 1 if glow_idx == 2 else 2), (0.34, 0.11, 0.24, glow_idx)):
        gsw = "fairy_glow" if g == 2 else "window_glow"
        b.add_sphere(r, loc=wpos((ox, 0, 0.68)), u_segs=10, v_segs=8, swatch=gsw, mat_index=g)
        b.add_cylinder(r * 0.42, r * 0.46, h * 0.45, segs=8, loc=wpos((ox, 0, 0.68 + r * 0.95)), swatch=gsw, mat_index=g)
        b.add_sphere(r * 0.35, loc=wpos((ox, 0, 0.68 + r * 1.3)), u_segs=8, v_segs=6, swatch="copper_warm")


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR RESEARCH INSTITUTE (8x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_institute_lv1(var):
    b = Pack2Builder(f"B_ResearchInstitute_Lv1_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 1, has_steps=False)

    if var == "A":
        top = b.add_chibi_wing((-0.35, 0.35, z0), (4.45, 2.85, 2.20), th["wall"], th["roof"], "gable", th["trim"])
        b.add_arched_door((-1.15, 0.35 - 1.42, z0), width=1.12, height=1.64, has_awning=True, awning_sw=th["accent"])
        b.add_tall_shop_window((0.68, 0.35 - 1.42, z0 + 1.15), width=1.56, height=1.08, frame_sw=th["trim"])
        add_observatory_dome(b, (2.35, 0.45, z0), radius=0.92, drum_h=1.15, wall_sw=th["wall"], dome_sw=th["roof"], metal_sw=th["metal"])
        add_blueprint_board(b, (-2.75, -1.35, z0), rot_z_deg=24)
        b.add_flower_tuft((2.45, -1.65, z0), scale=1.25, flower_sw=th["flower"])

    elif var == "B":
        top = b.add_chibi_wing((-0.45, 0.38, z0), (4.20, 2.80, 2.15), th["wall"], th["roof"], "hip", th["trim"])
        b.add_arched_door((-1.25, 0.38 - 1.40, z0), width=1.12, height=1.64)
        b.add_tall_shop_window((0.45, 0.38 - 1.40, z0 + 1.14), width=1.45, height=1.06, frame_sw=th["trim"])
        add_alchemy_flask_tower(b, (2.28, 0.35, z0), scale=1.02, glow_idx=2, cap_sw=th["roof"])
        add_bench_flask_props(b, (-2.65, -1.32, z0), rot_z_deg=18, glow_idx=2)
        b.add_chimney((-1.65, 1.05, top - 0.25), width=0.46, height=1.05, has_smoke_puff=True)

    elif var == "C":
        top = b.add_chibi_wing((0.0, 0.40, z0), (4.65, 2.85, 2.25), th["wall"], th["roof"], "gable", th["trim"])
        b.add_arched_door((0.0, 0.40 - 1.42, z0), width=1.14, height=1.66)
        b.add_arched_window((-1.38, 0.40 - 1.42, z0 + 1.18), width=0.78, height=0.92, has_shutters=True, shutter_sw=th["accent"])
        b.add_arched_window(( 1.38, 0.40 - 1.42, z0 + 1.18), width=0.78, height=0.92, has_shutters=True, shutter_sw=th["accent"])
        add_brass_gear_emblem(b, (0.0, 0.40 - 1.32, z0 + 2.75), radius=0.46, swatch="gold_bell")
        add_blueprint_board(b, (-2.85, -1.30, z0), rot_z_deg=26)
        add_bench_flask_props(b, (2.75, -1.30, z0), rot_z_deg=-18, glow_idx=1)

    else:  # var == "D"
        top = b.add_chibi_wing((-0.38, 0.38, z0), (4.25, 2.78, 2.18), th["wall"], th["roof"], "mansard", th["trim"])
        b.add_arched_door((-1.18, 0.38 - 1.38, z0), width=1.12, height=1.64, has_awning=True, awning_sw=th["accent"])
        b.add_tall_shop_window((0.55, 0.38 - 1.38, z0 + 1.14), width=1.48, height=1.06, frame_sw=th["trim"])
        # Cute glowing botanical skylight bay on right (framed glass greenhouse wing)
        b.add_chibi_wing((2.28, 0.42, z0), (1.38, 1.85, 1.55), "wall_peach", th["accent"], "dome", th["trim"])
        b.add_tall_shop_window((2.28, 0.42 - 0.92, z0 + 0.85), width=0.98, height=1.05, frame_sw=th["trim"])
        add_observatory_dome(b, (-0.38, 0.38, top - 0.14), radius=0.72, drum_h=0.38, wall_sw="cream_wall", dome_sw=th["accent"], metal_sw=th["metal"], tel_yaw_deg=18)
        b.add_flower_tuft((-2.65, -1.55, z0), scale=1.35, flower_sw=th["flower"], num_blooms=5)
        add_blueprint_board(b, (2.35, -1.45, z0), rot_z_deg=-22, board_sw="lavender_purple")

    return b.build_object(ground_to_zero=True)


def build_institute_lv2(var):
    b = Pack2Builder(f"B_ResearchInstitute_Lv2_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 2)

    if var == "A":
        top = b.add_chibi_wing((-0.45, 0.42, z0), (4.65, 2.95, 2.40), th["wall"], th["roof"], "gable", th["trim"])
        add_observatory_dome(b, (2.45, 0.42, z0), radius=1.12, drum_h=2.15, wall_sw=th["wall"], dome_sw=th["roof"], metal_sw=th["metal"])
        b.add_arched_door((-1.25, 0.42 - 1.46, z0), width=1.14, height=1.68, has_awning=True, awning_sw=th["accent"])
        b.add_tall_shop_window((0.55, 0.42 - 1.46, z0 + 1.18), width=1.68, height=1.12, frame_sw=th["trim"])
        add_solar_orrery(b, (-0.45, 0.42, top - 0.05), scale=1.0)
        add_blueprint_board(b, (-2.85, -1.50, z0), rot_z_deg=26)
        b.add_picket_fence((1.35, -2.25, z0 - 0.12), (3.15, -2.25, z0 - 0.12), height=0.58, swatch="white_clean")

    elif var == "B":
        top = b.add_chibi_wing((-0.55, 0.42, z0), (4.45, 2.90, 2.38), th["wall"], th["roof"], "mansard", th["trim"])
        b.add_arched_door((-1.35, 0.42 - 1.44, z0), width=1.14, height=1.68)
        b.add_tall_shop_window((0.35, 0.42 - 1.44, z0 + 1.18), width=1.62, height=1.10, frame_sw=th["trim"])
        add_alchemy_flask_tower(b, (2.42, 0.38, z0), scale=1.24, glow_idx=2, cap_sw=th["roof"])
        add_bench_flask_props(b, (-2.85, -1.45, z0), rot_z_deg=22, glow_idx=2)
        b.add_chimney((-1.85, 1.15, top - 0.15), width=0.50, height=1.18, has_smoke_puff=True)
        b.add_hanging_lantern((1.85, -1.85, z0 + 1.85), chain_len=0.22, glow_idx=2)

    elif var == "C":
        top = b.add_chibi_wing((0.25, 0.42, z0), (4.85, 2.95, 2.42), th["wall"], th["roof"], "gable", th["trim"])
        # Side clockwork bell/gear tower on left!
        t_top = b.add_chibi_wing((-2.58, 0.45, z0), (1.45, 1.55, 3.25), th["wall"], th["roof"], "hip", th["trim"])
        add_brass_gear_emblem(b, (-2.58, 0.45 - 0.80, z0 + 2.45), radius=0.48, swatch="gold_bell")
        add_brass_gear_emblem(b, (0.25, 0.42 - 1.36, z0 + 2.92), radius=0.52, swatch="copper_warm")
        b.add_arched_door((0.25, 0.42 - 1.46, z0), width=1.14, height=1.68)
        b.add_arched_window((-1.08, 0.42 - 1.46, z0 + 1.22), width=0.82, height=0.96, has_shutters=True, shutter_sw=th["accent"])
        b.add_arched_window(( 1.58, 0.42 - 1.46, z0 + 1.22), width=0.82, height=0.96, has_shutters=True, shutter_sw=th["accent"])
        add_blueprint_board(b, (2.75, -1.48, z0), rot_z_deg=-24)

    else:  # var == "D"
        top = b.add_chibi_wing((-0.48, 0.42, z0), (4.45, 2.90, 2.38), th["wall"], th["roof"], "dome", th["trim"])
        add_observatory_dome(b, (-0.48, 0.42, top - 0.45), radius=0.98, drum_h=0.68, wall_sw=th["wall"], dome_sw=th["accent"], metal_sw=th["metal"], tel_yaw_deg=18)
        # Side glowing greenhouse bay
        b.add_chibi_wing((2.35, 0.42, z0), (1.65, 2.15, 1.75), "cream_wall", th["accent"], "dome", th["trim"])
        b.add_tall_shop_window((2.35, 0.42 - 1.06, z0 + 0.95), width=1.18, height=1.15, frame_sw=th["trim"])
        b.add_arched_door((-1.32, 0.42 - 1.44, z0), width=1.14, height=1.68, has_awning=True, awning_sw=th["accent"])
        b.add_tall_shop_window((0.42, 0.42 - 1.44, z0 + 1.18), width=1.52, height=1.10, frame_sw=th["trim"])
        b.add_flower_tuft((-2.85, -1.60, z0), scale=1.40, flower_sw=th["flower"], num_blooms=5)
        add_bench_flask_props(b, (2.45, -1.55, z0), rot_z_deg=-15, glow_idx=2)

    return b.build_object(ground_to_zero=True)


def build_institute_lv3(var):
    b = Pack2Builder(f"B_ResearchInstitute_Lv3_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 3)

    if var == "A":
        # Two-story Astronomy Hall + Grand Rooftop Observatory Dome & Brass Orrery!
        b.add_chibi_wing((-0.35, 0.42, z0), (5.25, 3.05, 2.25), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((-0.35, 0.42, z0 + 2.20), (4.15, 2.55, 1.75), "plaza_cream", th["roof"], "flat_parapet", th["trim"])
        add_observatory_dome(b, (0.85, 0.42, top - 0.08), radius=1.24, drum_h=0.92, wall_sw="plaza_cream", dome_sw=th["roof"], metal_sw=th["metal"], tel_yaw_deg=-24)
        add_solar_orrery(b, (-1.45, 0.42, top - 0.04), scale=1.12)
        b.add_arched_door((-1.45, 0.42 - 1.52, z0), width=1.16, height=1.72, has_awning=True, awning_sw=th["accent"])
        b.add_tall_shop_window((0.68, 0.42 - 1.52, z0 + 1.18), width=2.05, height=1.16, frame_sw=th["trim"])
        for sx in (-1.28, -0.15, 0.98):
            b.add_arched_window((sx, 0.42 - 1.28, z0 + 3.08), width=0.72, height=0.88, has_shutters=True, shutter_sw=th["accent"])
        add_blueprint_board(b, (-3.05, -1.62, z0), rot_z_deg=26)
        b.add_flower_tuft((2.85, -1.65, z0), scale=1.35, flower_sw=th["flower"], num_blooms=5)

    elif var == "B":
        # Two-story Mint Alchemy Academy + Giant Glowing Flask Tower & Twin Lab Wings!
        b.add_chibi_wing((-0.52, 0.42, z0), (4.75, 3.00, 2.28), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((-0.52, 0.42, z0 + 2.24), (3.65, 2.45, 1.72), "cream_wall", th["roof"], "gable", th["trim"])
        add_alchemy_flask_tower(b, (2.48, 0.35, z0), scale=1.42, glow_idx=2, cap_sw=th["roof"])
        add_alchemy_flask_tower(b, (-0.52, 0.42, top - 0.25), scale=0.88, glow_idx=2, cap_sw=th["accent"])
        b.add_arched_door((-1.42, 0.42 - 1.50, z0), width=1.16, height=1.72)
        b.add_tall_shop_window((0.42, 0.42 - 1.50, z0 + 1.18), width=1.82, height=1.14, frame_sw=th["trim"])
        for sx in (-1.35, 0.32):
            b.add_round_window((sx, 0.42 - 1.22, z0 + 3.12), radius=0.35, has_flowerbox=True, flower_sw=th["flower"])
        add_bench_flask_props(b, (-3.00, -1.55, z0), rot_z_deg=22, glow_idx=2)

    elif var == "C":
        # Two-story Lavender Clockwork Hall + Tall Gear Turret & Illuminated Dial!
        b.add_chibi_wing((0.35, 0.42, z0), (4.95, 3.00, 2.28), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((0.35, 0.42, z0 + 2.24), (3.85, 2.45, 1.75), "cream_wall", th["roof"], "gable", th["trim"])
        # Tall corner clockwork tower on left
        b.add_chibi_wing((-2.62, 0.45, z0), (1.62, 1.65, 4.35), th["wall"], th["roof"], "hip", th["trim"])
        add_brass_gear_emblem(b, (-2.62, 0.45 - 0.84, z0 + 3.45), radius=0.56, swatch="gold_bell")
        add_brass_gear_emblem(b, (0.35, 0.42 - 1.26, top - 0.22), radius=0.58, swatch="copper_warm")
        b.add_arched_door((0.35, 0.42 - 1.50, z0), width=1.16, height=1.72)
        for sx in (-1.05, 1.75):
            b.add_arched_window((sx, 0.42 - 1.50, z0 + 1.20), width=0.86, height=1.00, has_shutters=True, shutter_sw=th["accent"])
        for sx in (-0.62, 1.32):
            b.add_arched_window((sx, 0.42 - 1.22, z0 + 3.12), width=0.72, height=0.88, has_flowerbox=True, flower_sw=th["flower"])
        add_blueprint_board(b, (2.95, -1.62, z0), rot_z_deg=-26)

    else:  # var == "D"
        # Two-story Berry Botanical Starlight Lab + Curved Glass Conservatory Wing!
        b.add_chibi_wing((-0.55, 0.42, z0), (4.70, 2.98, 2.26), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((-0.55, 0.42, z0 + 2.22), (3.55, 2.42, 1.68), "cream_wall", th["roof"], "dome", th["trim"])
        add_observatory_dome(b, (-0.55, 0.42, top - 0.35), radius=0.92, drum_h=0.55, wall_sw="cream_wall", dome_sw=th["accent"], metal_sw=th["metal"])
        # Side 2-tier glowing glass conservatory
        b.add_chibi_wing((2.42, 0.42, z0), (1.82, 2.25, 2.20), "wall_peach", th["accent"], "dome", th["trim"])
        b.add_tall_shop_window((2.42, 0.42 - 1.12, z0 + 1.18), width=1.32, height=1.35, frame_sw=th["trim"])
        b.add_arched_door((-1.45, 0.42 - 1.48, z0), width=1.16, height=1.72, has_awning=True, awning_sw=th["accent"])
        b.add_tall_shop_window((0.38, 0.42 - 1.48, z0 + 1.18), width=1.78, height=1.12, frame_sw=th["trim"])
        b.add_round_window((-0.55, 0.42 - 1.20, z0 + 3.12), radius=0.38, has_flowerbox=True, flower_sw=th["flower"])
        add_bench_flask_props(b, (-3.05, -1.58, z0), rot_z_deg=20, glow_idx=2)

    return b.build_object(ground_to_zero=True)


def build_institute_lv4(var):
    b = Pack2Builder(f"B_ResearchInstitute_Lv4_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 4)

    if var == "A":
        # GRAND ASTRONOMY ACADEMY — 2.5-Story Palace + Grand Corner Observatory + Solar Orrery Crown!
        b.add_chibi_wing((-0.45, 0.40, z0), (5.20, 3.10, 2.38), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((-0.45, 0.40, z0 + 2.34), (4.15, 2.55, 1.90), "plaza_cream", th["roof"], "flat_parapet", th["trim"])
        add_observatory_dome(b, (2.48, 0.40, z0), radius=1.22, drum_h=3.65, wall_sw=th["wall"], dome_sw=th["roof"], metal_sw=th["metal"], tel_yaw_deg=-22)
        b.add_torus(1.26, 0.08, major_segs=24, minor_segs=6, loc=(2.48, 0.40, z0 + 2.05), swatch="stone_light")
        b.add_round_window((2.48, 0.40 - 1.18, z0 + 1.15), radius=0.30, has_flowerbox=True, flower_sw=th["flower"])
        add_observatory_dome(b, (-1.15, 0.40, top - 0.08), radius=1.08, drum_h=0.72, wall_sw="plaza_cream", dome_sw=th["accent"], metal_sw=th["metal"], tel_yaw_deg=18)
        add_solar_orrery(b, (0.68, 0.40, top - 0.04), scale=1.25)
        b.add_arched_door((-1.48, 0.40 - 1.54, z0), width=1.20, height=1.76, has_awning=True, awning_sw=th["accent"])
        b.add_tall_shop_window((0.62, 0.40 - 1.54, z0 + 1.22), width=2.08, height=1.22, frame_sw=th["trim"])
        for sx in (-1.45, -0.35, 0.75):
            b.add_arched_window((sx, 0.40 - 1.28, z0 + 3.30), width=0.72, height=0.92, has_shutters=True, shutter_sw=th["accent"], has_flowerbox=True, flower_sw=th["flower"])
        add_blueprint_board(b, (-3.15, -1.68, z0), rot_z_deg=26)
        add_bench_flask_props(b, (2.68, -1.65, z0), rot_z_deg=-18, glow_idx=1)

    elif var == "B":
        # GRAND ALCHEMY INSTITUTE — Twin Glowing Alembic Towers + Central Copper-Pipe Laboratory!
        b.add_chibi_wing((0.0, 0.40, z0), (4.55, 3.08, 2.38), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((0.0, 0.40, z0 + 2.34), (3.55, 2.50, 1.88), "cream_wall", th["roof"], "mansard", th["trim"])
        add_alchemy_flask_tower(b, (0.0, 0.40, top - 0.06), scale=1.18, glow_idx=2, cap_sw=th["roof"])
        for side in (-1.0, 1.0):
            add_alchemy_flask_tower(b, (side * 2.82, 0.40, z0), scale=1.28, glow_idx=2, cap_sw=th["roof"])
            b.add_arched_window((side * 0.92, 0.40 - 1.25, z0 + 3.30), width=0.72, height=0.90, has_shutters=True, shutter_sw=th["accent"])
        b.add_arched_door((-1.10, 0.40 - 1.54, z0), width=1.18, height=1.74)
        b.add_tall_shop_window((0.68, 0.40 - 1.54, z0 + 1.22), width=1.78, height=1.18, frame_sw=th["trim"])
        add_bench_flask_props(b, (-2.85, -1.65, z0), rot_z_deg=20, glow_idx=2)
        add_blueprint_board(b, (2.85, -1.65, z0), rot_z_deg=-24)

    elif var == "C":
        # GRAND CLOCKWORK INVENTION PALACE — Twin Gear Towers + Illuminated Mechanical Rooftop Crest!
        b.add_chibi_wing((0.0, 0.40, z0), (4.65, 3.08, 2.38), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((0.0, 0.40, z0 + 2.34), (3.65, 2.50, 1.92), "cream_wall", th["roof"], "gable", th["trim"])
        add_brass_gear_emblem(b, (0.0, 0.40 - 1.25, top + 0.12), radius=0.74, swatch="gold_bell")
        for side in (-1.0, 1.0):
            tx = side * 2.82
            b.add_chibi_wing((tx, 0.40, z0), (1.48, 1.65, 4.45), th["wall"], th["roof"], "hip", th["trim"])
            add_brass_gear_emblem(b, (tx, 0.40 - 0.84, z0 + 3.45), radius=0.48, swatch="copper_warm")
            b.add_round_window((tx, 0.40 - 0.82, z0 + 1.65), radius=0.32)
        b.add_arched_door((0.0, 0.40 - 1.54, z0), width=1.20, height=1.76)
        for sx in (-1.35, 1.35):
            b.add_arched_window((sx, 0.40 - 1.54, z0 + 1.22), width=0.82, height=1.04, has_shutters=True, shutter_sw=th["accent"])
        for sx in (-0.92, 0.92):
            b.add_arched_window((sx, 0.40 - 1.25, z0 + 3.32), width=0.72, height=0.88, has_flowerbox=True, flower_sw=th["flower"])
        add_blueprint_board(b, (-2.85, -1.65, z0), rot_z_deg=24)
        add_solar_orrery(b, (2.82, 0.40, z0 + 5.75), scale=0.85)

    else:  # var == "D"
        # GRAND BOTANICAL STARLIGHT CONSERVATORY — 2.5-Story Berry Dome + Dual Glowing Glass Wings!
        b.add_chibi_wing((0.0, 0.40, z0), (4.55, 3.05, 2.38), th["wall"], th["roof"], "mansard", th["trim"])
        top = b.add_chibi_wing((0.0, 0.40, z0 + 2.34), (3.45, 2.48, 1.85), "cream_wall", th["roof"], "dome", th["trim"])
        add_observatory_dome(b, (0.0, 0.40, top - 0.25), radius=1.02, drum_h=0.58, wall_sw="cream_wall", dome_sw=th["accent"], metal_sw=th["metal"])
        for side in (-1.0, 1.0):
            wx = side * 2.82
            b.add_chibi_wing((wx, 0.42, z0), (1.58, 2.15, 2.55), "wall_peach", th["accent"], "dome", th["trim"])
            b.add_tall_shop_window((wx, 0.42 - 1.08, z0 + 1.32), width=1.18, height=1.45, frame_sw=th["trim"])
            b.add_flower_tuft((wx, -1.35, z0), scale=1.35, flower_sw=th["flower"], num_blooms=5)
        b.add_arched_door((-1.05, 0.40 - 1.52, z0), width=1.18, height=1.74, has_awning=True, awning_sw=th["accent"])
        b.add_tall_shop_window((0.72, 0.40 - 1.52, z0 + 1.22), width=1.68, height=1.16, frame_sw=th["trim"])
        for sx in (-0.85, 0.85):
            b.add_arched_window((sx, 0.40 - 1.24, z0 + 3.28), width=0.68, height=0.88, has_flowerbox=True, flower_sw=th["flower"])
        add_bench_flask_props(b, (2.65, -1.68, z0), rot_z_deg=-20, glow_idx=2)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Pilot 1: Building 16 B_ResearchInstitute Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_institute_lv1, 2: build_institute_lv2, 3: build_institute_lv3, 4: build_institute_lv4}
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

    print(f"[Audit] All 16 B_ResearchInstitute verified <= 8x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_ResearchInstitute.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_ResearchInstitute_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.28 if lv == 1 else (-2.50 if lv <= 3 else -2.65),
        dist_fn=lambda lv: 15.2 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 2.0 + (lv - 1) * 0.52,
    )
    print(f"[Done] 16 B_ResearchInstitute Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
