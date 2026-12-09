"""
Art_Pack3 Accessories: 3 Remaining Head Plants + 3 4★~5★ / Hidden Limited Headwear + 1 Hand Sparkler (7 FBXs)
for 《唐唐笨笨团团镇》.

Uses exact v1.4 Tuanzi socket coordinates:
  - Socket_Sprout = ( 0.000,  0.000, 0.988)
      1. A_Plant_Mushroom    (Plump spotted red fairytale mushroom sprouting on head!)
      2. A_Plant_Strawberry  (Juicy ruby strawberry + green leaf crown + tiny white blossom!)
      3. A_Plant_Sunflower   (Cheerful golden sunflower with cocoa seed disc & leaves!)
  - Socket_Head   = ( 0.000,  0.000, 1.000)
      4. A_Hat_CraftGoggles      (4★ FineCraftFactory brass artisan goggles & leather strap!)
      5. A_Hat_OnsenTowel        (4★ OnsenBathhouse warm folded cream bath towel perched on head!)
      6. A_Hat_CelebrationCrown  (5★ Wonder Celebration / Hidden Royal Golden Star Crown!)
  - Socket_Hand_R = (-0.242, -0.004, 0.232)
      7. A_Prop_FireworkSparkler (Festive glowing fairy-star wand/sparkler!)

Run via:
  D:/blender/blender.exe --background --python-exit-code 1 --python ArtSource/Pack3/scripts/build_pack3_accessories.py
"""
import os
import sys
import math
import numpy as np
import bpy
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack3_common import (  # noqa: E402
    VERSION,
    PACK3_PREVIEW_DIR,
    Pack3Builder,
    clear_scene,
    sync_pack3_palette_texture,
    export_pack3_fbx,
    save_pack3_blend,
    save_pack3_sheet_png,
    audit_mesh_object,
    append_tuanzi_reference,
    setup_studio,
    aim_camera,
    render_to_numpy,
)

SOCKET_HEAD   = ( 0.000,  0.000, 1.000)
SOCKET_SPROUT = ( 0.000,  0.000, 0.988)
SOCKET_HAND_R = (-0.242, -0.004, 0.232)


# ---------------------------------------------------------------------------
# 1. THREE REMAINING HEAD PLANTS (Origin at Socket_Sprout)
# ---------------------------------------------------------------------------
def build_plant_mushroom():
    """Cute plump red-capped fairytale mushroom with cream stem & white polka dots."""
    b = Pack3Builder("A_Plant_Mushroom")
    # Chubby cream stem growing slightly tilted forward-right for jaunty chibi charm
    b.add_capsule((0.0, 0.0, -0.008), (0.012, -0.014, 0.088), 0.044, 0.036, segs=16, swatch="cream_wall")
    # Soft scalloped underside gills
    b.add_sphere((0.125, 0.125, 0.045), loc=(0.015, -0.018, 0.088), rot_deg=(12, 8, 0),
                 u_segs=18, v_segs=10, swatch="butter_wall")
    # Plump dome red mushroom cap
    prof = [
        (0.0, 0.085), (0.128, 0.085), (0.145, 0.105), (0.132, 0.155),
        (0.095, 0.195), (0.045, 0.218), (0.0, 0.224),
    ]
    b.add_lathe(prof, segs=24, loc=(0.015, -0.018, 0.0), rot_deg=(12, 8, 0), swatch="mushroom_red")
    # Adorable cream-white mushroom spots on cap
    spots = [
        (0.015, -0.140, 0.138, 0.030),
        (0.115, -0.075, 0.146, 0.026),
        (-0.090, -0.068, 0.150, 0.028),
        (0.075, 0.082, 0.152, 0.026),
        (-0.065, 0.085, 0.144, 0.025),
        (0.015, -0.030, 0.214, 0.032),
    ]
    for sx, sy, sz, sr in spots:
        b.add_sphere((sr, sr, sr * 0.72), loc=(sx, sy, sz), u_segs=10, v_segs=6, swatch="white_clean")
    return b.build_object(ground_to_zero=False)


def build_plant_strawberry():
    """Plump ruby strawberry perched on head with leafy sepal crown, golden seeds & blossom."""
    b = Pack3Builder("A_Plant_Strawberry")
    # Short vibrant stem + two fresh side leaves at base
    b.add_capsule((0.0, 0.0, -0.006), (0.0, -0.012, 0.045), 0.018, 0.015, segs=10, swatch="sprout_green")
    b.add_plump_leaf((0.0, -0.008, 0.022), 0.12, 0.048, 0.018, -16, -24, arch_h=0.024, swatch="clover_green")
    b.add_plump_leaf((0.0, -0.008, 0.022), 0.11, 0.045, 0.017, -20, 162, arch_h=0.022, swatch="clover_green")
    # Plump heart-shaped ruby berry tilted jauntily forward
    prof = [
        (0.0, 0.030), (0.075, 0.042), (0.105, 0.088), (0.098, 0.145),
        (0.065, 0.195), (0.025, 0.222), (0.0, 0.228),
    ]
    b.add_lathe(prof, segs=22, loc=(0.0, -0.014, 0.0), rot_deg=(14, -6, 0), swatch="rose_red")
    # Tiny golden seeds around berry
    for ring_z, ring_r, count in ((0.085, 0.102, 7), (0.142, 0.092, 6)):
        for i in range(count):
            ang = 2.0 * math.pi * (i + (0.5 if ring_z > 0.1 else 0.0)) / count
            b.add_sphere((0.012, 0.012, 0.016),
                         loc=(math.cos(ang) * ring_r, -0.014 + math.sin(ang) * ring_r - (ring_z - 0.04) * 0.22, ring_z),
                         u_segs=6, v_segs=4, swatch="wheat_gold")
    # Leafy green crown collar + tiny white strawberry flower on side
    for i in range(5):
        ang = i * 72.0 + 18.0
        b.add_plump_leaf((0.0, -0.014, 0.040), 0.088, 0.036, 0.014, -10, ang, arch_h=0.015, swatch="sprout_green")
    fc = Vector((0.092, -0.055, 0.072))
    b.add_sphere(0.020, loc=fc, u_segs=8, v_segs=6, swatch="gold_bell")
    for i in range(5):
        a = 2.0 * math.pi * i / 5.0
        b.add_sphere((0.024, 0.018, 0.012), loc=fc + Vector((math.cos(a) * 0.030, -0.008, math.sin(a) * 0.030)),
                     u_segs=8, v_segs=6, swatch="white_clean")
    return b.build_object(ground_to_zero=False)


def build_plant_sunflower():
    """Cheerful sunny golden sunflower facing forward-up with seeded cocoa disc & stem leaves."""
    b = Pack3Builder("A_Plant_Sunflower")
    b.add_capsule((0.0, 0.0, -0.006), (0.0, -0.018, 0.125), 0.022, 0.017, segs=12, swatch="sprout_green")
    b.add_plump_leaf((0.0, -0.008, 0.050), 0.115, 0.048, 0.018, -18, -18, arch_h=0.026, swatch="clover_green")
    b.add_plump_leaf((0.0, -0.008, 0.050), 0.110, 0.046, 0.017, -22, 198, arch_h=0.024, swatch="clover_green")

    fc = Vector((0.0, -0.032, 0.165))
    tilt_deg = 42.0
    tr = math.radians(tilt_deg)
    # Green sepal backing + warm cocoa seed center
    b.add_sphere((0.086, 0.086, 0.036), loc=fc + Vector((0.0, 0.015, -0.012)),
                 rot_deg=(tilt_deg, 0, 0), u_segs=14, v_segs=8, swatch="clover_green")
    b.add_sphere((0.082, 0.082, 0.044), loc=fc, rot_deg=(tilt_deg, 0, 0),
                 u_segs=16, v_segs=10, swatch="sunflower_brown")
    # 12 bright overlapping golden petals
    for i in range(12):
        ang = 2.0 * math.pi * i / 12.0
        lx, ly = math.cos(ang) * 0.124, math.sin(ang) * 0.124
        pos = fc + Vector((lx, ly * math.cos(tr), ly * math.sin(tr)))
        sw = "tulip_yellow" if i % 2 == 0 else "gold_bell"
        b.add_sphere((0.066, 0.036, 0.020), loc=pos,
                     rot_deg=(tilt_deg * math.sin(ang), -tilt_deg * math.cos(ang), math.degrees(ang)),
                     u_segs=10, v_segs=6, swatch=sw)
    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# 2. THREE 4★~5★ / LIMITED HEAD ACCESSORIES (Origin at Socket_Head)
# ---------------------------------------------------------------------------
def build_hat_craft_goggles():
    """4★ FineCraftFactory brass artisan cap + glowing aqua twin goggles perched cleanly above eyes."""
    b = Pack3Builder("A_Hat_CraftGoggles")
    # Snug caramel leather aviator/artisan cap above Tuanzi forehead (z >= -0.095)
    prof = [
        (0.24, -0.092), (0.305, -0.104), (0.315, -0.068), (0.295, 0.010),
        (0.248, 0.095), (0.165, 0.155), (0.075, 0.182), (0.0, 0.188),
    ]
    b.add_lathe(prof, segs=30, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="leather_tan")
    # Leather goggle strap wrapping around cap
    b.add_torus(0.304, 0.028, major_segs=28, minor_segs=8, loc=(0, 0, -0.055),
                scale=(1.08, 0.98, 0.92), swatch="wood_dark")
    # Twin brass goggle barrels with fairy-glow cyan lenses on front (-Y)
    for sx in (-0.115, 0.115):
        g_loc = (sx, -0.295, -0.035)
        rot = (82, 0, -18 if sx < 0 else 18)
        b.add_cylinder(0.088, 0.084, 0.085, segs=18, loc=g_loc, rot_deg=rot,
                       bevel_caps=0.015, swatch="copper_warm")
        b.add_torus(0.084, 0.016, major_segs=18, minor_segs=6, loc=(sx * 1.04, -0.332, -0.040),
                    rot_deg=rot, swatch="gold_bell")
        b.add_cylinder(0.066, 0.066, 0.032, segs=16, loc=(sx * 1.04, -0.326, -0.040),
                       rot_deg=rot, swatch="fairy_glow", mat_index=2)
    # Center brass bridge & top rivet
    b.add_rounded_box((0.095, 0.045, 0.036), loc=(0, -0.310, -0.035), bevel=0.012, swatch="gold_bell")
    b.add_sphere(0.036, loc=(0, 0, 0.195), u_segs=10, v_segs=8, swatch="copper_warm")
    return b.build_object(ground_to_zero=False)


def build_hat_onsen_towel():
    """4★ OnsenBathhouse classic folded warm cream hot-spring towel + tiny wooden soap ducky!"""
    b = Pack3Builder("A_Hat_OnsenTowel")
    # Plump folded terry towel resting softly on top of Tuanzi's head (keeps cute face fully visible!)
    b.add_rounded_box((0.38, 0.30, 0.092), loc=(0, 0.0, -0.005), rot_deg=(-4, 0, 0),
                      bevel=0.038, segments=3, swatch="white_clean")
    # Second neat folded layer with sakura-pink woven stripe band
    b.add_rounded_box((0.35, 0.27, 0.062), loc=(0, 0.006, 0.056), rot_deg=(-4, 0, 0),
                      bevel=0.026, segments=2, swatch="cream_wall")
    for ox in (-0.11, 0.11):
        b.add_rounded_box((0.032, 0.285, 0.068), loc=(ox, 0.006, 0.056), rot_deg=(-4, 0, 0),
                          bevel=0.012, swatch="sakura_pink")
    # Adorable miniature golden rubber ducky / yuzu fruit perched off-center on towel!
    b.add_sphere((0.056, 0.056, 0.048), loc=(0.075, -0.035, 0.115), u_segs=12, v_segs=8, swatch="tulip_yellow")
    b.add_plump_leaf((0.075, -0.035, 0.155), 0.055, 0.024, 0.010, -18, 25, arch_h=0.012, swatch="sprout_green")
    return b.build_object(ground_to_zero=False)


def build_hat_celebration_crown():
    """5★ Wonder Celebration Royal Golden Star Crown with pastel jewels & glowing star finial."""
    b = Pack3Builder("A_Hat_CelebrationCrown")
    # Plush crimson velvet inner cap cushion
    b.add_sphere((0.23, 0.22, 0.14), loc=(0, 0, 0.045), u_segs=20, v_segs=12, swatch="merchant_velvet")
    # Sculpted golden flared crown band sitting above forehead
    prof = [
        (0.22, -0.065), (0.268, -0.072), (0.282, -0.035), (0.296, 0.055),
        (0.320, 0.115), (0.275, 0.115), (0.250, 0.035), (0.235, -0.045),
    ]
    b.add_lathe(prof, segs=28, scale=(1.06, 0.98, 1.0), cap_bottom=False, swatch="gold_bell")
    # Bottom pearl trim rim
    b.add_torus(0.266, 0.024, major_segs=28, minor_segs=8, loc=(0, 0, -0.060),
                scale=(1.06, 0.98, 0.95), swatch="white_clean")
    # 6 royal crown spires with jewel pearls & glowing front star
    gem_swatches = ["rose_red", "crystal_cyan", "sakura_pink", "fairy_glow", "lavender_purple", "crystal_cyan"]
    for i in range(6):
        ang = math.radians(-90.0 + i * 60.0)
        cx = math.cos(ang) * 0.285 * 1.06
        cy = math.sin(ang) * 0.285 * 0.98
        h = 0.155 if i == 0 else 0.115
        b.add_cylinder(0.052, 0.012, h, segs=8, loc=(cx, cy, 0.105 + h * 0.42), swatch="gold_bell")
        m_idx = 2 if i == 0 else 0
        tip_sw = "fairy_glow" if i == 0 else "white_clean"
        b.add_sphere(0.034 if i == 0 else 0.026, loc=(cx, cy, 0.105 + h + 0.012),
                     u_segs=10, v_segs=8, swatch=tip_sw, mat_index=m_idx)
        # Gem on crown band
        gx = math.cos(ang) * 0.296 * 1.06
        gy = math.sin(ang) * 0.296 * 0.98
        g_sw = gem_swatches[i]
        b.add_sphere((0.032, 0.032, 0.038), loc=(gx, gy, 0.012), u_segs=10, v_segs=8,
                     swatch=g_sw, mat_index=2 if g_sw == "fairy_glow" else 0)
    # Top glowing celebration orb finial
    b.add_sphere(0.048, loc=(0, 0, 0.215), u_segs=12, v_segs=8, swatch="window_glow", mat_index=1)
    return b.build_object(ground_to_zero=False)


def build_prop_firework_sparkler():
    """Festive firework sparkler / star wand held in Hand_R for FineCraftFactory & Celebrations."""
    b = Pack3Builder("A_Prop_FireworkSparkler")
    # Wooden/candy-striped handle gripped at (0,0,0) pointing up-outward
    b.add_capsule((0.0, 0.0, -0.06), (-0.08, -0.08, 0.22), 0.018, 0.016, segs=10, swatch="wood_light")
    b.add_cylinder(0.038, 0.036, 0.10, segs=12, loc=(-0.055, -0.055, 0.15), rot_deg=(18, -18, 0),
                   bevel_caps=0.012, swatch="awning_red")
    # Glowing golden-fairy sparkler star cluster at tip
    tip = (-0.095, -0.095, 0.265)
    b.add_sphere(0.058, loc=tip, u_segs=12, v_segs=8, swatch="window_glow", mat_index=1)
    for dx, dy, dz in ((0.06, 0, 0.02), (-0.06, 0, 0.02), (0, 0.06, 0.02), (0, -0.06, 0.02), (0, 0, 0.075)):
        b.add_sphere(0.026, loc=(tip[0] + dx, tip[1] + dy, tip[2] + dz), u_segs=8, v_segs=6,
                     swatch="fairy_glow", mat_index=2)
    return b.build_object(ground_to_zero=False)


def main():
    print(f"=== Pack3 Accessories: 3 Plants + 3 Limited Hats + 1 Sparkler ({VERSION}) ===")
    clear_scene()
    sync_pack3_palette_texture()

    plants = [build_plant_mushroom(), build_plant_strawberry(), build_plant_sunflower()]
    hats = [build_hat_craft_goggles(), build_hat_onsen_towel(), build_hat_celebration_crown()]
    sparkler = build_prop_firework_sparkler()

    all_acc = plants + hats + [sparkler]
    for o in all_acc:
        info = audit_mesh_object(o)
        export_pack3_fbx(o, "Accessories")
        print(f"  Exported {o.name}: size=({info['dx']:.3f}, {info['dy']:.3f}, {info['dz']:.3f})m tris={info['tris']}")

    save_pack3_blend("Pack3_Accessories.blend")

    # Render live 1.0m Tuanzi fitting sheet: Row 0 = 3 Plants, Row 1 = 3 Hats (+ Sparkler on Crown)
    studio_objs, cam_obj = setup_studio(floor_radius=12.0)
    tmp_path = os.path.join(PACK3_PREVIEW_DIR, "_tmp_shot.png")
    for o in all_acc:
        o.hide_render = True

    rig, t_objs = append_tuanzi_reference((0, 0, 0), 0.0)
    sp = next((o for o in t_objs if "Sprout" in o.name), None)
    if sp is not None:
        sp.hide_render = True

    cell = 420
    sheet = np.zeros((cell * 2, cell * 3, 4), dtype=np.float32)

    # Row 0: 3 Plants at Socket_Sprout
    for c_idx, p_obj in enumerate(plants):
        p_obj.hide_render = False
        p_obj.location = SOCKET_SPROUT
        bpy.context.view_layer.update()
        aim_camera(cam_obj, (-0.95, -2.25, 1.15), (0.0, 0.0, 0.72), lens=56.0)
        sheet[0:cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
        p_obj.hide_render = True

    # Row 1: 3 Hats at Socket_Head (CraftGoggles + Sparkler on col 0, OnsenTowel on col 1, Crown + Sparkler on col 2)
    for c_idx, h_obj in enumerate(hats):
        h_obj.hide_render = False
        h_obj.location = SOCKET_HEAD
        if c_idx in (0, 2):
            sparkler.hide_render = False
            sparkler.location = SOCKET_HAND_R
        bpy.context.view_layer.update()
        aim_camera(cam_obj, (-1.05, -2.35, 1.12), (0.0, 0.0, 0.68), lens=54.0)
        sheet[cell:cell * 2, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
        h_obj.hide_render = True
        sparkler.hide_render = True

    save_pack3_sheet_png(sheet, "Preview_Pack3_Accessories_Fit.png")
    for so in studio_objs + t_objs:
        if so.name in bpy.data.objects:
            bpy.data.objects.remove(so, do_unlink=True)
    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] Pack3 7 Accessories ({VERSION}) complete!")


if __name__ == "__main__":
    main()
