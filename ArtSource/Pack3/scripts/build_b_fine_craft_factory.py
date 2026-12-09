"""
Art_Pack3 Building 2 — B_FineCraftFactory (4★ Stained-Glass, Clockwork & Firework Atelier, 4x4 = 8.0m x 8.0m, 16 variants)
for 《唐唐笨笨团团镇》.

Distinct silhouette & zero-homogenization design:
  - Grand artisanal brick-and-copper atelier with a giant glowing STAINED-GLASS ROSE WINDOW
    framed inside an arched cathedral gable facing front (-Y),
  - Glassblowing furnace dome & twin copper chimney flues with glowing glass ember vents on the left,
  - Decorative exterior BRASS CLOCKWORK GEARWHEEL assembly + festive FIREWORK ROCKET RACK
    (colorful star-tipped festival rockets) on the right courtyard deck!
  - Lv1: Single-bay stained-glass studio + glass kiln + outdoor workbench (~4.7m)
  - Lv2: + tall copper flue chimney + firework rocket launch/assembly rack + arched skylight (~5.8m)
  - Lv3: + giant interlocking brass exterior gearwheels + second glass atelier bay (~6.6m)
  - Lv4: + crystal spire cupola + glowing fairy-prism crystal tower + festival string lights (~7.6m)
  - Footprint strictly centered <= 7.96m x 7.96m, grounded min_z >= -0.02m, 3 shared materials only.

Run via:
  D:/blender/blender.exe --background --python-exit-code 1 --python ArtSource/Pack3/scripts/build_b_fine_craft_factory.py
"""
import os
import sys
import math
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack3_common import (  # noqa: E402
    VERSION,
    Pack3Builder,
    clear_scene,
    sync_pack3_palette_texture,
    export_pack3_fbx,
    save_pack3_blend,
    audit_mesh_object,
    render_pack3_4views,
)

THEMES = {
    "A": {"wall": "cream_wall", "brick": "brick_warm", "roof": "roof_slate", "metal": "copper_warm",
          "accent": "gold_bell", "rocket": "awning_red", "glass": "crystal_cyan"},
    "B": {"wall": "plaza_cream", "brick": "stone_mid", "roof": "postman_blue", "metal": "gold_bell",
          "accent": "crystal_cyan", "rocket": "tulip_yellow", "glass": "crystal_pink"},
    "C": {"wall": "wall_peach", "brick": "brick_red", "roof": "merchant_velvet", "metal": "copper_warm",
          "accent": "sakura_pink", "rocket": "sakura_deep", "glass": "crystal_cyan"},
    "D": {"wall": "wall_mint", "brick": "stone_light", "roof": "roof_sage", "metal": "copper_warm",
          "accent": "gold_bell", "rocket": "maple_orange", "glass": "crystal_pink"},
}


def add_gearwheel(b, loc, radius, thickness, teeth=10, rot_deg=(90, 0, 0), swatch="gold_bell"):
    """Stylized chunky brass gearwheel."""
    x, y, z = loc
    b.add_torus(radius * 0.84, thickness * 0.55, major_segs=20, minor_segs=6,
                loc=loc, rot_deg=rot_deg, swatch=swatch)
    b.add_cylinder(radius * 0.28, radius * 0.28, thickness * 1.35, segs=12,
                   loc=loc, rot_deg=rot_deg, bevel_caps=0.02, swatch="copper_warm")
    for i in range(teeth):
        ang = 2.0 * math.pi * i / teeth
        if abs(rot_deg[0] - 90) < 5:
            # Gear in X-Z plane (facing -Y)
            tx = x + math.cos(ang) * radius
            tz = z + math.sin(ang) * radius
            b.add_rounded_box((radius * 0.20, thickness, radius * 0.22),
                              loc=(tx, y, tz), rot_deg=(0, -math.degrees(ang), 0), bevel=0.02, swatch=swatch)
            if i % 2 == 0:
                sx = x + math.cos(ang) * radius * 0.52
                sz = z + math.sin(ang) * radius * 0.52
                b.add_rounded_box((radius * 0.56, thickness * 0.6, 0.08),
                                  loc=(sx, y, sz), rot_deg=(0, -math.degrees(ang), 0), bevel=0.015, swatch=swatch)
        else:
            # Gear in Y-Z plane (facing +X)
            ty = y + math.cos(ang) * radius
            tz = z + math.sin(ang) * radius
            b.add_rounded_box((thickness, radius * 0.20, radius * 0.22),
                              loc=(x, ty, tz), rot_deg=(math.degrees(ang), 0, 0), bevel=0.02, swatch=swatch)


def add_stained_rose_window(b, loc, radius=0.95):
    """Iconic glowing colorful stained-glass rose window facing front (-Y)."""
    x, y, z = loc
    b.add_torus(radius, 0.12, major_segs=24, minor_segs=8, loc=(x, y, z), rot_deg=(90, 0, 0), swatch="iron_dark")
    b.add_cylinder(radius * 0.92, radius * 0.92, 0.10, segs=24, loc=(x, y + 0.03, z),
                   rot_deg=(90, 0, 0), swatch="window_glow", mat_index=1)
    # Glowing colorful glass petals & center fairy crystal
    petals = ["crystal_cyan", "sakura_pink", "tulip_yellow", "fairy_glow",
              "lavender_purple", "tulip_coral", "candy_mint", "fairy_glow"]
    for i, sw in enumerate(petals):
        ang = 2.0 * math.pi * i / len(petals)
        px = x + math.cos(ang) * radius * 0.52
        pz = z + math.sin(ang) * radius * 0.52
        m_idx = 2 if sw == "fairy_glow" else 0
        b.add_sphere((radius * 0.24, 0.08, radius * 0.24), loc=(px, y - 0.03, pz),
                     u_segs=10, v_segs=6, swatch=sw, mat_index=m_idx)
        # Iron spoke
        b.add_capsule((x, y - 0.05, z), (x + math.cos(ang) * radius * 0.96, y - 0.05, z + math.sin(ang) * radius * 0.96),
                      0.028, 0.028, segs=6, swatch="iron_dark")
    b.add_sphere((radius * 0.26, 0.10, radius * 0.26), loc=(x, y - 0.05, z),
                 u_segs=12, v_segs=8, swatch="fairy_glow", mat_index=2)


def add_firework_rocket(b, loc, height=0.88, body_sw="awning_red", tip_sw="gold_bell", tilt=(0, 0, 0)):
    """Cute chunky festival firework rocket with glowing star tip."""
    x, y, z = loc
    b.add_cylinder(0.11, 0.11, height * 0.68, segs=12, loc=(x, y, z + height * 0.36),
                   rot_deg=tilt, bevel_caps=0.02, swatch=body_sw)
    b.add_torus(0.115, 0.022, major_segs=12, minor_segs=6, loc=(x, y, z + height * 0.45),
                rot_deg=tilt, swatch="white_clean")
    b.add_cylinder(0.15, 0.02, height * 0.34, segs=12, loc=(x, y, z + height * 0.84),
                   rot_deg=tilt, swatch=tip_sw)
    b.add_sphere(0.055, loc=(x, y, z + height * 1.04), u_segs=8, v_segs=6, swatch="fairy_glow", mat_index=2)


def build_fine_craft_factory(lv, var):
    name = f"B_FineCraftFactory_Lv{lv}_{var}"
    th = THEMES[var]
    b = Pack3Builder(name)

    # 1. Sturdy stone-and-brick atelier courtyard (4x4 <= 7.96m)
    z0 = b.add_plot_base(4, 4, lv, grass_margin=0.22, terrace_sw="stone_mid", accent_sw="stone_warm")

    # 2. Central Cathedral-Gable Atelier Hall
    hall_w, hall_d = 4.25, 3.65
    hall_h = 2.95 + (lv - 1) * 0.42
    hx, hy = 0.10, 0.72
    b.add_rounded_box((hall_w, hall_d, hall_h), loc=(hx, hy, z0 + hall_h * 0.5),
                      bevel=0.12, swatch=th["wall"], taper_top=0.98)
    b.add_rounded_box((hall_w + 0.18, hall_d + 0.18, 0.78), loc=(hx, hy, z0 + 0.39),
                      bevel=0.08, swatch=th["brick"])
    # Corner copper pilasters
    for cx in (-hall_w * 0.48, hall_w * 0.48):
        for cy in (-hall_d * 0.48, hall_d * 0.48):
            b.add_cylinder(0.14, 0.13, hall_h + 0.15, segs=10, loc=(hx + cx, hy + cy, z0 + hall_h * 0.5),
                           swatch=th["metal"])

    # Steep artisan gable roof + glowing skylight ridge
    rise = 1.75
    ang = math.degrees(math.atan2(rise, hall_w * 0.5))
    b.add_rounded_box((hall_w * 0.94, hall_d * 0.94, rise * 1.05),
                      loc=(hx, hy, z0 + hall_h + rise * 0.42), bevel=0.06, swatch=th["wall"], taper_top=0.08)
    b.add_rounded_box((hall_w * 0.66 + 0.35, hall_d + 0.55, 0.22),
                      loc=(hx - hall_w * 0.28, hy, z0 + hall_h + rise * 0.54),
                      rot_deg=(0, -ang, 0), bevel=0.06, swatch=th["roof"])
    b.add_rounded_box((hall_w * 0.66 + 0.35, hall_d + 0.55, 0.22),
                      loc=(hx + hall_w * 0.28, hy, z0 + hall_h + rise * 0.54),
                      rot_deg=(0, ang, 0), bevel=0.06, swatch=th["roof"])
    # Glowing skylight crest along roof ridge
    b.add_rounded_box((0.55, hall_d * 0.72, 0.44), loc=(hx, hy, z0 + hall_h + rise + 0.05),
                      bevel=0.06, swatch="window_glow", mat_index=1)
    b.add_rounded_box((0.68, hall_d * 0.78, 0.12), loc=(hx, hy, z0 + hall_h + rise + 0.32),
                      bevel=0.03, swatch=th["metal"])

    # Front grand arched workshop doorway + SIGNATURE STAINED-GLASS ROSE WINDOW above!
    fy = hy - hall_d * 0.5
    b.add_arched_window((hx, fy - 0.06, z0 + 1.05), width=1.42, height=1.82, frame_sw="wood_dark", glow_mat=1)
    b.add_rounded_box((1.78, 0.56, 0.18), loc=(hx, fy - 0.34, z0 + 2.02), bevel=0.05, swatch=th["metal"])
    add_stained_rose_window(b, (hx, fy - 0.06, z0 + hall_h + 0.38), radius=0.92 if lv >= 2 else 0.78)

    # 3. Left Wing: Glassblowing Furnace Dome + Twin Copper Chimney Flues!
    fx, fyc = -2.42, 0.52
    b.add_cylinder(1.12, 1.04, 1.85, segs=18, loc=(fx, fyc, z0 + 0.92), bevel_caps=0.06, swatch=th["brick"])
    b.add_sphere((1.08, 1.08, 0.92), loc=(fx, fyc, z0 + 1.85), u_segs=18, v_segs=12, swatch=th["metal"])
    # Glowing furnace mouth facing front
    b.add_arched_window((fx, fyc - 1.04, z0 + 0.85), width=0.78, height=0.96, frame_sw="iron_dark", glow_mat=1)
    # Tall copper flue stack
    flue_h = 2.15 + lv * 0.58
    b.add_cylinder(0.36, 0.28, flue_h, segs=14, loc=(fx - 0.15, fyc + 0.25, z0 + 2.25 + flue_h * 0.5),
                   bevel_caps=0.04, swatch=th["metal"])
    b.add_torus(0.34, 0.065, major_segs=14, minor_segs=6, loc=(fx - 0.15, fyc + 0.25, z0 + 2.25 + flue_h),
                swatch=th["accent"])
    if lv >= 2:
        b.add_cylinder(0.24, 0.20, flue_h * 0.78, segs=12, loc=(fx + 0.45, fyc + 0.45, z0 + 2.15 + flue_h * 0.39),
                       bevel_caps=0.03, swatch="iron_dark")

    # 4. Right Wing: Precision Clockwork Gearwheels + Firework Assembly Rack!
    if lv >= 2:
        # Firework rocket crate & colorful rockets on front-right deck
        rx, ry = 2.55, -1.62
        b.add_rounded_box((1.55, 1.15, 0.62), loc=(rx, ry, z0 + 0.31), bevel=0.05, swatch="wood_mid")
        b.add_rounded_box((1.62, 1.22, 0.10), loc=(rx, ry, z0 + 0.64), bevel=0.03, swatch=th["metal"])
        rocket_colors = [th["rocket"], "sky_pastel", "tulip_yellow", "lavender_purple"]
        for i, col in enumerate(rocket_colors):
            ox = -0.48 + i * 0.32
            add_firework_rocket(b, (rx + ox, ry - 0.10, z0 + 0.66), height=0.84 + (i % 2) * 0.18,
                                body_sw=col, tip_sw=th["accent"], tilt=(6 if i % 2 == 0 else -5, 0, 0))

    if lv >= 3:
        # Giant decorative interlocking brass gearwheels mounted on right side wall!
        add_gearwheel(b, (hx + hall_w * 0.5 + 0.22, hy - 0.35, z0 + 2.15), radius=0.92, thickness=0.18,
                      teeth=10, rot_deg=(0, 90, 0), swatch="gold_bell")
        add_gearwheel(b, (hx + hall_w * 0.5 + 0.22, hy + 0.85, z0 + 3.05), radius=0.58, thickness=0.16,
                      teeth=8, rot_deg=(0, 90, 0), swatch=th["metal"])

    if lv >= 4:
        # Crystal prism spire turret & glowing stained-glass display stand in front-left!
        sx, sy = -2.45, -1.95
        b.add_cylinder(0.68, 0.56, 0.58, segs=12, loc=(sx, sy, z0 + 0.29), bevel_caps=0.05, swatch="stone_light")
        b.add_cylinder(0.32, 0.04, 1.38, segs=6, loc=(sx, sy, z0 + 1.22), bevel_caps=0.03,
                       swatch="fairy_glow", mat_index=2)
        b.add_cylinder(0.22, 0.03, 0.95, segs=6, loc=(sx + 0.34, sy + 0.15, z0 + 0.95),
                       rot_deg=(12, -16, 0), swatch=th["glass"])
        b.add_cylinder(0.20, 0.03, 0.88, segs=6, loc=(sx - 0.32, sy - 0.12, z0 + 0.92),
                       rot_deg=(-14, 14, 0), swatch="crystal_pink")
        # Festoon lights across front courtyard
        b.add_festoon_lights((fx, fy - 0.55, z0 + 2.55), (2.85, fy - 0.55, z0 + 2.55), count=7, sag=0.32)

    # Warm glowing workshop lanterns flanking entrance
    for lx in (-1.35, 1.55):
        b.add_cylinder(0.06, 0.075, 1.85, segs=8, loc=(lx, -2.65, z0 + 0.92), swatch="iron_dark")
        b.add_lantern_orb((lx, -2.65, z0 + 1.92), radius=0.14, glow_mat=1)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Art_Pack3 B_FineCraftFactory (16 variants, {VERSION}) ===")
    clear_scene()
    sync_pack3_palette_texture()

    preview_entries = []
    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = build_fine_craft_factory(lv, var)
            info = audit_mesh_object(obj, max_width=7.96, max_depth=7.96)
            export_pack3_fbx(obj, "Buildings")
            if var == "A":
                preview_entries.append((obj, 13.5, 2.7 + lv * 0.35))
            if lv == 4:
                print(f"  {obj.name}: size=({info['dx']:.2f},{info['dy']:.2f},{info['dz']:.2f})m tris={info['tris']}")

    save_pack3_blend("Pack3_B_FineCraftFactory.blend")
    render_pack3_4views(preview_entries, "Preview_B_FineCraftFactory_4Views.png")
    print("[Done] B_FineCraftFactory 16 variants complete!")


if __name__ == "__main__":
    main()
