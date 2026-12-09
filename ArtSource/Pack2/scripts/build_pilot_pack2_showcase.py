"""
Art_Pack2 Pilot Showcase & Self-Check Verification Suite
for 《唐唐笨笨团团镇》.

Loads the exported Pilot .blend masters (B_ResearchInstitute, B_CornerCafe,
Pilot Accessories & Street Props) + Pack1 roads/trees + real 1.0m v1.4 Tuanzis
and renders:
  1. Preview_Pilot_Pack2_4Views.png      (4x4: Front, 3/4 Hero, Side, Back across Lv1..Lv4 & Var A..D)
  2. Preview_Pilot_Pack2_ScaleLineup.png (Lv1 -> Lv4 scale lineup alongside 1.0m costumed Tuanzis)
  3. Preview_Pilot_Pack2_DayNight.png    (Side-by-side Day vs Night emissive town street comparison)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_pilot_pack2_showcase.py
"""
import os
import sys
import math
import numpy as np
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack2_common import (  # noqa: E402
    VERSION,
    PROJECT_ROOT,
    PACK2_DIR,
    PACK2_PREVIEW_DIR,
    clear_scene,
    append_tuanzi_reference,
    setup_studio,
    aim_camera,
    render_to_numpy,
    save_pack2_sheet_png,
    render_4views_sheet,
)

PACK1_DIR = os.path.join(PROJECT_ROOT, "ArtSource", "Pack1")
SOCKET_HEAD   = ( 0.000,  0.000, 1.000)
SOCKET_HAND_R = (-0.242, -0.004, 0.232)
SOCKET_BACK   = ( 0.000,  0.155, 0.255)


def load_objects_from(base_dir, blend_name, obj_names):
    path = os.path.join(base_dir, blend_name)
    with bpy.data.libraries.load(path, link=False) as (df, dt):
        dt.objects = [n for n in df.objects if n in obj_names]
    out = {}
    for o in dt.objects:
        if o is not None:
            bpy.context.scene.collection.objects.link(o)
            o.hide_render = True
            out[o.name] = o
    return out


def place(obj, loc, rot_z=0.0, duplicate=False):
    target = obj
    if duplicate:
        target = obj.copy()
        target.data = obj.data
        bpy.context.scene.collection.objects.link(target)
    target.location = loc
    target.rotation_euler = (0.0, 0.0, math.radians(rot_z))
    target.hide_render = False
    return target


def spawn_costumed_tuanzi(accs, loc, yaw_deg, hat_name, hand_name=None, back_name=None):
    rig, t_objs = append_tuanzi_reference(loc, yaw_deg)
    sp = next((o for o in t_objs if "Sprout" in o.name), None)
    if sp:
        sp.hide_render = True
    ang = math.radians(yaw_deg)
    ca, sa = math.cos(ang), math.sin(ang)

    def world_sock(s):
        return (loc[0] + s[0] * ca - s[1] * sa, loc[1] + s[0] * sa + s[1] * ca, loc[2] + s[2])

    if hat_name:
        place(accs[hat_name], world_sock(SOCKET_HEAD), yaw_deg, duplicate=True)
    if hand_name:
        place(accs[hand_name], world_sock(SOCKET_HAND_R), yaw_deg, duplicate=True)
    if back_name:
        place(accs[back_name], world_sock(SOCKET_BACK), yaw_deg, duplicate=True)


def render_4views():
    clear_scene()
    inst = load_objects_from(PACK2_DIR, "Pack2_B_ResearchInstitute.blend", [
        "B_ResearchInstitute_Lv1_B",
        "B_ResearchInstitute_Lv4_A",
    ])
    cafe = load_objects_from(PACK2_DIR, "Pack2_B_CornerCafe.blend", [
        "B_CornerCafe_Lv2_C",
        "B_CornerCafe_Lv4_D",
    ])
    entries = [
        (inst["B_ResearchInstitute_Lv1_B"], 15.2, 2.0),
        (inst["B_ResearchInstitute_Lv4_A"], 18.6, 3.2),
        (cafe["B_CornerCafe_Lv2_C"],        13.8, 2.3),
        (cafe["B_CornerCafe_Lv4_D"],        16.4, 3.1),
    ]
    render_4views_sheet(entries, "Preview_Pilot_Pack2_4Views.png", cell=420)


def render_scale_lineup():
    clear_scene()
    inst = load_objects_from(PACK2_DIR, "Pack2_B_ResearchInstitute.blend", [
        "B_ResearchInstitute_Lv1_A", "B_ResearchInstitute_Lv2_B",
        "B_ResearchInstitute_Lv3_C", "B_ResearchInstitute_Lv4_A",
    ])
    cafe = load_objects_from(PACK2_DIR, "Pack2_B_CornerCafe.blend", [
        "B_CornerCafe_Lv1_A", "B_CornerCafe_Lv2_B",
        "B_CornerCafe_Lv3_C", "B_CornerCafe_Lv4_D",
    ])
    accs = load_objects_from(PACK2_DIR, "Pack2_Pilot_PropsAndAcc.blend", [
        "A_Hat_Scholar", "A_Prop_Scholar_Flask", "A_Prop_Scholar_Blueprint",
        "A_Hat_Clerk", "A_Prop_Clerk_Tray",
    ])

    studio_objs, cam_obj = setup_studio(floor_radius=45.0)
    tmp_path = os.path.join(PACK2_PREVIEW_DIR, "_tmp_shot.png")

    # Back row: Research Institute Lv1..Lv4 (8x6m each, spaced 9.4m apart)
    inst_xs = [-14.1, -4.7, 4.7, 14.1]
    for idx, k in enumerate(("B_ResearchInstitute_Lv1_A", "B_ResearchInstitute_Lv2_B",
                             "B_ResearchInstitute_Lv3_C", "B_ResearchInstitute_Lv4_A")):
        place(inst[k], (inst_xs[idx], 7.4, 0.0), 0.0)
        spawn_costumed_tuanzi(accs, (inst_xs[idx] + 0.7, 4.35, 0.10), -12.0,
                              "A_Hat_Scholar", "A_Prop_Scholar_Flask", "A_Prop_Scholar_Blueprint")

    # Front row: Corner Cafe Lv1..Lv4 (6x6m each, spaced 8.4m apart)
    cafe_xs = [-12.6, -4.2, 4.2, 12.6]
    for idx, k in enumerate(("B_CornerCafe_Lv1_A", "B_CornerCafe_Lv2_B",
                             "B_CornerCafe_Lv3_C", "B_CornerCafe_Lv4_D")):
        place(cafe[k], (cafe_xs[idx], -3.6, 0.0), 0.0)
        spawn_costumed_tuanzi(accs, (cafe_xs[idx] + 0.65, -6.70, 0.10), 8.0,
                              "A_Hat_Clerk", "A_Prop_Clerk_Tray", None)

    aim_camera(cam_obj, (0.0, -45.5, 18.2), (0.0, 1.4, 2.2), lens=40.0)
    img = render_to_numpy(1920, 860, tmp_path)
    save_pack2_sheet_png(img, "Preview_Pilot_Pack2_ScaleLineup.png")
    if os.path.exists(tmp_path):
        os.remove(tmp_path)


def render_day_night_diorama():
    clear_scene()
    inst = load_objects_from(PACK2_DIR, "Pack2_B_ResearchInstitute.blend", [
        "B_ResearchInstitute_Lv4_A", "B_ResearchInstitute_Lv3_B",
    ])
    cafe = load_objects_from(PACK2_DIR, "Pack2_B_CornerCafe.blend", [
        "B_CornerCafe_Lv4_A", "B_CornerCafe_Lv3_C",
    ])
    props = load_objects_from(PACK2_DIR, "Pack2_Pilot_PropsAndAcc.blend", [
        "A_Hat_Scholar", "A_Prop_Scholar_Flask", "A_Prop_Scholar_Blueprint",
        "A_Hat_Clerk", "A_Prop_Clerk_Tray",
        "E_Prop_CafeUmbrellaSet", "E_Prop_DessertSignboard", "E_Lamp_CommercialString",
    ])
    roads = load_objects_from(PACK1_DIR, "Pack1_Roads.blend", [
        "E_Road_CreamPlaza_Straight", "E_Road_WarmBrick_Straight", "E_Road_CreamPlaza_T",
    ])
    trees = load_objects_from(PACK1_DIR, "Pack1_Greenery.blend", [
        "E_Tree_SakuraBloom", "E_Tree_RoundOak", "E_Bush_TrimmedHedge",
    ])
    lamps = load_objects_from(PACK1_DIR, "Pack1_Lamps.blend", [
        "E_Lamp_IronVintage", "E_Lamp_DoublePlaza",
    ])

    # North commercial/research row (y = +4.4)
    place(inst["B_ResearchInstitute_Lv4_A"], (-6.8, 4.4, 0.0), 0.0)
    place(cafe["B_CornerCafe_Lv4_A"],        ( 0.8, 4.4, 0.0), 0.0)
    place(inst["B_ResearchInstitute_Lv3_B"], ( 8.4, 4.4, 0.0), 0.0)
    place(cafe["B_CornerCafe_Lv3_C"],        (-7.4, -4.6, 0.0), 14.0)

    # 2.0m Avenue along y = 0.0 and side branch x = 0.8
    for gx in range(-12, 14, 2):
        if gx == 0:
            place(roads["E_Road_CreamPlaza_T"], (0.0, 0.0, 0.0), 0.0)
        else:
            place(roads["E_Road_CreamPlaza_Straight"], (float(gx), 0.0, 0.0), 90.0, duplicate=(gx != -12))
    place(roads["E_Road_WarmBrick_Straight"], (0.0, -2.0, 0.0), 0.0)
    place(roads["E_Road_WarmBrick_Straight"], (0.0, -4.0, 0.0), 0.0, duplicate=True)

    # Commercial string light arch + street props + Pack1 lamps & trees
    place(props["E_Lamp_CommercialString"], (0.0, -2.2, 0.0), 0.0)
    place(props["E_Prop_CafeUmbrellaSet"],  (4.4, -2.6, 0.0), 12.0)
    place(props["E_Prop_CafeUmbrellaSet"],  (6.8, -2.6, 0.0), -18.0, duplicate=True)
    place(props["E_Prop_DessertSignboard"], (-2.2, -1.5, 0.0), -15.0)
    place(props["E_Prop_DessertSignboard"], ( 2.5, -1.5, 0.0), 15.0, duplicate=True)

    place(lamps["E_Lamp_DoublePlaza"], (-4.2, -1.4, 0.0), 0.0)
    place(lamps["E_Lamp_IronVintage"], ( 9.2, -1.4, 0.0), 180.0)
    place(trees["E_Tree_SakuraBloom"], (-11.6, 4.4, 0.0), 15.0)
    place(trees["E_Tree_RoundOak"],    ( 13.0, 4.2, 0.0), -20.0)
    place(trees["E_Bush_TrimmedHedge"], (-2.8, 1.3, 0.0), 0.0)
    place(trees["E_Bush_TrimmedHedge"], ( 4.4, 1.3, 0.0), 0.0, duplicate=True)

    # 1.0m Tuanzis wearing new Scholar & Clerk outfits!
    spawn_costumed_tuanzi(props, (-6.2, -0.1, 0.08), -14.0, "A_Hat_Scholar", "A_Prop_Scholar_Flask", "A_Prop_Scholar_Blueprint")
    spawn_costumed_tuanzi(props, ( 0.4,  0.1, 0.08),  12.0, "A_Hat_Clerk",   "A_Prop_Clerk_Tray",    None)
    spawn_costumed_tuanzi(props, ( 7.8, -0.1, 0.08), -20.0, "A_Hat_Scholar", "A_Prop_Scholar_Flask", None)
    spawn_costumed_tuanzi(props, (-0.1, -3.2, 0.08),   8.0, "A_Hat_Clerk",   "A_Prop_Clerk_Tray",    None)

    tmp_path = os.path.join(PACK2_PREVIEW_DIR, "_tmp_shot.png")
    dw, dh = 960, 620
    sheet = np.zeros((dh, dw * 2, 4), dtype=np.float32)

    day_objs, cam_d = setup_studio(floor_radius=45.0, night_mode=False)
    aim_camera(cam_d, (0.0, -26.8, 13.6), (0.0, 1.2, 2.0), lens=38.0)
    sheet[:, 0:dw, :] = render_to_numpy(dw, dh, tmp_path)

    for o in day_objs:
        bpy.data.objects.remove(o, do_unlink=True)
    night_objs, cam_n = setup_studio(floor_radius=45.0, night_mode=True)
    for lp_pos, lp_col, lp_en in [
        (( 0.0, -2.2, 2.8), (1.0, 0.84, 0.46), 340),
        ((-4.2, -1.4, 2.8), (1.0, 0.82, 0.44), 320),
        (( 9.2, -1.4, 2.6), (1.0, 0.82, 0.44), 300),
        ((-6.8,  2.2, 2.8), (1.0, 0.84, 0.48), 340),
        (( 0.8,  2.2, 2.8), (1.0, 0.82, 0.44), 360),
        (( 8.4,  2.2, 2.8), (0.56, 0.98, 0.86), 360),
        ((-7.4, -2.4, 2.5), (1.0, 0.82, 0.46), 280),
    ]:
        ld = bpy.data.lights.new("_Pack2NightPt", type='POINT')
        ld.energy = lp_en
        ld.color = lp_col
        ld.shadow_soft_size = 0.55
        lo = bpy.data.objects.new("_Pack2NightPt", ld)
        bpy.context.scene.collection.objects.link(lo)
        lo.location = lp_pos
    aim_camera(cam_n, (0.0, -26.8, 13.6), (0.0, 1.2, 2.0), lens=38.0)
    sheet[:, dw:dw * 2, :] = render_to_numpy(dw, dh, tmp_path)

    save_pack2_sheet_png(sheet, "Preview_Pilot_Pack2_DayNight.png")
    if os.path.exists(tmp_path):
        os.remove(tmp_path)


def main():
    print(f"=== Pack2 Pilot Verification Suite ({VERSION}) ===")
    render_4views()
    render_scale_lineup()
    render_day_night_diorama()
    print(f"[Done] Pilot 4-Views, Scale Lineup & Day/Night Comparison ({VERSION}) complete!")


if __name__ == "__main__":
    main()
