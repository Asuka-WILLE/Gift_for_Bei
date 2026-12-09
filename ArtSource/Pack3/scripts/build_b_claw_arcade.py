"""
Art_Pack3 Building 4 — B_ClawArcade (4★ Whimsical Pastel Claw-Machine & Prize Arcade, 4x4 = 8.0m x 8.0m, 16 variants)
for 《唐唐笨笨团团镇》.

Distinct silhouette & zero-homogenization design:
  - Playful rounded candy-pastel game palace with HUGE curved panoramic storefront glass windows
    (WindowGlow backplate + visible colorful MINIATURE CLAW MACHINES inside with plush balls & claws!),
  - Iconic rooftop GIANT MECHANICAL CLAW & GLOWING STAR/HEART NEON-FEEL MARQUEE SIGN
    (FairyGlow + WindowGlow marquee bulbs framing the arcade crown!),
  - Scalloped candy-striped entrance canopy, plush prize display pods & outdoor gachapon machines!
  - Lv1: Single-story pastel claw hall + 3 visible front claw machines + candy awning (~4.6m)
  - Lv2: + illuminated marquee sign crown + outdoor twin gachapon capsule dispensers (~5.6m)
  - Lv3: + 2nd floor prize dome gallery + giant rooftop mechanical claw grabbing a glowing star (~6.8m)
  - Lv4: + twin neon fairy-glow star pylons + draped carnival lights & giant heart emblem (~7.6m)
  - Footprint strictly centered <= 7.96m x 7.96m, grounded min_z >= -0.02m, 3 shared materials only.

Run via:
  D:/blender/blender.exe --background --python-exit-code 1 --python ArtSource/Pack3/scripts/build_b_claw_arcade.py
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
    "A": {"wall": "wall_peach", "accent": "sakura_deep", "accent2": "sky_pastel", "trim": "white_clean",
          "roof": "sakura_pink", "awning": "awning_red", "star": "tulip_yellow"},
    "B": {"wall": "wall_mint", "accent": "candy_mint", "accent2": "tulip_yellow", "trim": "white_clean",
          "roof": "mushroom_teal", "awning": "candy_mint", "star": "gold_bell"},
    "C": {"wall": "plaza_cream", "accent": "lavender_purple", "accent2": "sakura_pink", "trim": "white_clean",
          "roof": "mushroom_berry", "awning": "lavender_purple", "star": "crystal_cyan"},
    "D": {"wall": "butter_wall", "accent": "tulip_coral", "accent2": "postman_blue", "trim": "cream_wall",
          "roof": "mushroom_amber", "awning": "tulip_coral", "star": "tulip_yellow"},
}


def add_mini_claw_machine(b, loc, body_sw="sakura_pink", plush_sw="tulip_yellow"):
    """Visible miniature claw machine tucked inside the arcade display window."""
    x, y, z = loc
    # Lower pastel cabinet base
    b.add_rounded_box((0.76, 0.54, 0.62), loc=(x, y, z + 0.31), bevel=0.05, swatch=body_sw)
    # Joystick & prize chute
    b.add_rounded_box((0.30, 0.08, 0.24), loc=(x + 0.15, y - 0.27, z + 0.24), bevel=0.02, swatch="iron_dark")
    b.add_sphere(0.055, loc=(x - 0.16, y - 0.28, z + 0.56), u_segs=8, v_segs=6, swatch="awning_red")
    # Glowing upper glass prize showcase + 3 plush balls + tiny metal claw!
    b.add_rounded_box((0.72, 0.46, 0.86), loc=(x, y + 0.02, z + 1.05), bevel=0.04,
                      swatch="window_glow", mat_index=1)
    for ox, oy, oz, sw in ((-0.16, -0.06, 0.76, plush_sw), (0.14, -0.08, 0.78, "white_clean"), (0.0, -0.06, 0.94, "crystal_pink")):
        b.add_sphere(0.12, loc=(x + ox, y + oy, z + oz), u_segs=8, v_segs=6, swatch=sw)
    # Tiny silver gantry claw hanging from top
    b.add_capsule((x, y - 0.04, z + 1.44), (x, y - 0.04, z + 1.18), 0.025, 0.025, segs=6, swatch="metal_soft")
    b.add_rounded_box((0.78, 0.56, 0.18), loc=(x, y, z + 1.54), bevel=0.04, swatch=body_sw)


def add_gachapon_pod(b, loc, cap_sw="sky_pastel"):
    """Cute round gachapon capsule machine outside the arcade."""
    x, y, z = loc
    b.add_rounded_box((0.52, 0.52, 0.66), loc=(x, y, z + 0.33), bevel=0.05, swatch=cap_sw)
    b.add_sphere(0.32, loc=(x, y, z + 0.94), u_segs=14, v_segs=10, swatch="fairy_glow", mat_index=2)
    b.add_sphere(0.09, loc=(x - 0.08, y - 0.10, z + 0.88), u_segs=8, v_segs=6, swatch="sakura_pink")
    b.add_sphere(0.09, loc=(x + 0.10, y - 0.08, z + 0.92), u_segs=8, v_segs=6, swatch="tulip_yellow")
    b.add_cylinder(0.24, 0.16, 0.14, segs=12, loc=(x, y, z + 1.28), swatch=cap_sw)


def add_giant_rooftop_claw_sign(b, loc, th):
    """Unmistakable arcade rooftop landmark: giant mechanical 3-prong claw grasping a glowing star!"""
    x, y, z = loc
    # Glowing neon marquee signboard frame
    b.add_rounded_box((3.55, 0.42, 1.05), loc=(x, y, z + 0.52), bevel=0.10, swatch=th["accent"])
    b.add_rounded_box((3.22, 0.24, 0.72), loc=(x, y - 0.14, z + 0.52), bevel=0.05,
                      swatch="window_glow", mat_index=1)
    # Neon marquee border bulbs (alternating FairyGlow & WindowGlow!)
    for i in range(9):
        bx = x - 1.52 + i * 0.38
        for bz in (z + 0.12, z + 0.94):
            m_idx = 2 if (i % 2 == 0) else 1
            b.add_sphere(0.068, loc=(bx, y - 0.24, bz), u_segs=8, v_segs=6,
                         swatch="fairy_glow" if m_idx == 2 else "window_glow", mat_index=m_idx)
    # Giant mechanical crane arch & 3 silver claw prongs hovering over a big glowing plush star!
    b.add_torus(0.95, 0.12, major_segs=18, minor_segs=6, loc=(x, y, z + 1.48), rot_deg=(90, 0, 0), swatch=th["accent2"])
    b.add_cylinder(0.22, 0.18, 0.38, segs=12, loc=(x, y, z + 2.25), swatch="metal_soft")
    for ang_deg in (-90, 30, 150):
        rad = math.radians(ang_deg)
        p0 = (x + math.cos(rad) * 0.16, y + math.sin(rad) * 0.16, z + 2.12)
        p1 = (x + math.cos(rad) * 0.58, y + math.sin(rad) * 0.58, z + 1.68)
        p2 = (x + math.cos(rad) * 0.36, y + math.sin(rad) * 0.36, z + 1.24)
        b.add_capsule(p0, p1, 0.065, 0.058, segs=8, swatch="metal_soft")
        b.add_capsule(p1, p2, 0.058, 0.042, segs=8, swatch="metal_soft")
    # Glowing pastel plush prize orb gripped by the claw!
    b.add_sphere(0.42, loc=(x, y, z + 1.42), u_segs=14, v_segs=10, swatch="fairy_glow", mat_index=2)
    b.add_sphere(0.24, loc=(x, y - 0.28, z + 1.42), u_segs=10, v_segs=8, swatch=th["star"])


def build_claw_arcade(lv, var):
    name = f"B_ClawArcade_Lv{lv}_{var}"
    th = THEMES[var]
    b = Pack3Builder(name)

    # 1. Bright carnival checker plaza pad (4x4 <= 7.96m)
    z0 = b.add_plot_base(4, 4, lv, grass_margin=0.22, terrace_sw="plaza_cream", accent_sw=th["wall"])

    # 2. Main Rounded Candy Arcade Hall
    w, d = 5.45, 4.10
    h = 2.65 if lv <= 2 else 3.85
    cx, cy = 0.0, 0.55
    b.add_rounded_box((w, d, h), loc=(cx, cy, z0 + h * 0.5), bevel=0.28, swatch=th["wall"])
    b.add_rounded_box((w + 0.18, d + 0.18, 0.42), loc=(cx, cy, z0 + 0.21), bevel=0.10, swatch=th["accent"])
    # Colorful horizontal neon-style trim band
    b.add_rounded_box((w + 0.16, d + 0.16, 0.18), loc=(cx, cy, z0 + 2.48), bevel=0.05,
                      swatch="fairy_glow", mat_index=2)

    # Front central glowing double arcade entrance + candy striped awning
    fy = cy - d * 0.5
    b.add_arched_window((0.0, fy - 0.08, z0 + 1.08), width=1.48, height=1.82, frame_sw=th["accent"], glow_mat=1)
    b.add_striped_canopy((0.0, fy - 0.10, z0 + 2.26), width=2.25, depth=0.95, stripes=7,
                         sw_a=th["awning"], sw_b="white_clean")

    # Iconic Showcase Bays flanking entrance with VISIBLE miniature claw machines inside!
    for side, sw_m, sw_p in ((-1.78, th["accent"], "tulip_yellow"), (1.78, th["accent2"], "sakura_pink")):
        # Recessed bay frame
        b.add_rounded_box((1.55, 0.65, 1.88), loc=(side, fy - 0.15, z0 + 1.06), bevel=0.08, swatch=th["trim"])
        add_mini_claw_machine(b, (side - 0.34, fy - 0.25, z0 + 0.22), body_sw=sw_m, plush_sw=sw_p)
        add_mini_claw_machine(b, (side + 0.34, fy - 0.25, z0 + 0.22), body_sw=th["star"], plush_sw="candy_mint")

    # Curved pastel roof dome / carnival parapet
    b.add_rounded_box((w + 0.35, d + 0.35, 0.34), loc=(cx, cy, z0 + h + 0.14), bevel=0.10, swatch=th["roof"])
    # Side & back glowing porthole windows + pastel candy star plaques for 360-degree silhouette detail
    for sx_dir in (-1.0, 1.0):
        wx = cx + sx_dir * (w * 0.5 + 0.04)
        for wy in (cy - 0.85, cy + 0.85):
            b.add_torus(0.50, 0.09, major_segs=18, minor_segs=6, loc=(wx, wy, z0 + 1.48), rot_deg=(0, 90, 0), swatch=th["accent2"])
            b.add_cylinder(0.44, 0.44, 0.10, segs=18, loc=(wx, wy, z0 + 1.48), rot_deg=(0, 90, 0), swatch="window_glow", mat_index=1)
            if lv >= 3:
                b.add_torus(0.38, 0.07, major_segs=16, minor_segs=6, loc=(wx, wy, z0 + 3.16), rot_deg=(0, 90, 0), swatch=th["trim"])
                b.add_cylinder(0.32, 0.32, 0.08, segs=16, loc=(wx, wy, z0 + 3.16), rot_deg=(0, 90, 0), swatch="fairy_glow", mat_index=2)
    for bx in (-1.35, 0.0, 1.35):
        b.add_torus(0.46, 0.08, major_segs=16, minor_segs=6, loc=(bx, cy + d * 0.5 + 0.04, z0 + 1.48), rot_deg=(90, 0, 0), swatch=th["accent"])
        b.add_cylinder(0.40, 0.40, 0.08, segs=16, loc=(bx, cy + d * 0.5 + 0.04, z0 + 1.48), rot_deg=(90, 0, 0), swatch="window_glow", mat_index=1)
    if lv >= 3:
        # 2nd-floor panoramic glowing gallery windows!
        for wx in (-1.55, 0.0, 1.55):
            b.add_arched_window((wx, fy - 0.06, z0 + 3.16), width=1.08, height=0.98, frame_sw=th["trim"], glow_mat=1)
        # Fluted carnival dome on top
        b.add_sphere((w * 0.38, d * 0.38, 1.15), loc=(cx, cy + 0.25, z0 + h + 0.22),
                     u_segs=20, v_segs=10, swatch=th["roof"])

    # Rooftop marquee sign (Lv2+) -> full Giant Claw Sign (Lv3+)
    if lv == 1:
        b.add_rounded_box((2.85, 0.36, 0.78), loc=(0.0, fy + 0.35, z0 + h + 0.65), bevel=0.08, swatch=th["accent"])
        b.add_rounded_box((2.50, 0.20, 0.50), loc=(0.0, fy + 0.22, z0 + h + 0.65), bevel=0.04,
                          swatch="window_glow", mat_index=1)
    elif lv == 2:
        b.add_rounded_box((3.45, 0.42, 0.98), loc=(0.0, fy + 0.32, z0 + h + 0.75), bevel=0.10, swatch=th["accent"])
        b.add_rounded_box((3.10, 0.24, 0.68), loc=(0.0, fy + 0.18, z0 + h + 0.75), bevel=0.05,
                          swatch="window_glow", mat_index=1)
        for i in range(7):
            bx = -1.35 + i * 0.45
            b.add_sphere(0.075, loc=(bx, fy + 0.08, z0 + h + 1.24), u_segs=8, v_segs=6,
                         swatch="fairy_glow" if i % 2 == 0 else "window_glow", mat_index=2 if i % 2 == 0 else 1)
    else:
        add_giant_rooftop_claw_sign(b, (0.0, fy + 0.45, z0 + h + 0.34), th)

    # Outdoor Gachapon dispensers & star neon pylons in front plaza
    if lv >= 2:
        add_gachapon_pod(b, (-2.85, -2.35, z0), cap_sw=th["accent"])
        add_gachapon_pod(b, (2.85, -2.35, z0), cap_sw=th["accent2"])

    if lv >= 4:
        # Twin glowing carnival star pylons & draped fairy lights across front plaza!
        for sx in (-3.25, 3.25):
            b.add_cylinder(0.16, 0.12, 2.55, segs=10, loc=(sx, -2.88, z0 + 1.27), swatch=th["accent"])
            b.add_sphere(0.28, loc=(sx, -2.88, z0 + 2.68), u_segs=12, v_segs=8, swatch="fairy_glow", mat_index=2)
        b.add_festoon_lights((-3.25, -2.88, z0 + 2.45), (3.25, -2.88, z0 + 2.45), count=9, sag=0.38)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Art_Pack3 B_ClawArcade (16 variants, {VERSION}) ===")
    clear_scene()
    sync_pack3_palette_texture()

    preview_entries = []
    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = build_claw_arcade(lv, var)
            info = audit_mesh_object(obj, max_width=7.96, max_depth=7.96)
            export_pack3_fbx(obj, "Buildings")
            if var == "A":
                preview_entries.append((obj, 13.5, 2.6 + lv * 0.38))
            if lv == 4:
                print(f"  {obj.name}: size=({info['dx']:.2f},{info['dy']:.2f},{info['dz']:.2f})m tris={info['tris']}")

    save_pack3_blend("Pack3_B_ClawArcade.blend")
    render_pack3_4views(preview_entries, "Preview_B_ClawArcade_4Views.png")
    print("[Done] B_ClawArcade 16 variants complete!")


if __name__ == "__main__":
    main()
