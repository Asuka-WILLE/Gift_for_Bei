"""
Art_Pack2 Batch 2 Verification Showcase — 4-Views + Commercial Street Day & Night Panorama
for 《唐唐笨笨团团镇》.

Loads all 4 Batch 2 buildings (MaterialWorkshop, CraftWorkshop, MilkTeaShop, ConvenienceStore),
Batch 2 Artisan/Patissier/Clerk accessories & commercial props, and Pack1 roads/greenery to render:
  1. Preview_Batch2_4Views.png           (4x4 Front, 3/4, Side, Back across all 4 buildings)
  2. Preview_Batch2_Commerce_DayNight.png (Day vs Night panoramic commercial street comparison)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_batch2_showcase.py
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


def spawn_tuanzi(accs, loc, yaw_deg, hat_name, hand_name):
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


def render_4views():
    clear_scene()
    mw = load_objects_from(PACK2_DIR, "Pack2_B_MaterialWorkshop.blend", ["B_MaterialWorkshop_Lv4_A"])
    cw = load_objects_from(PACK2_DIR, "Pack2_B_CraftWorkshop.blend",    ["B_CraftWorkshop_Lv4_A"])
    mt = load_objects_from(PACK2_DIR, "Pack2_B_MilkTeaShop.blend",      ["B_MilkTeaShop_Lv4_B"])
    cs = load_objects_from(PACK2_DIR, "Pack2_B_ConvenienceStore.blend", ["B_ConvenienceStore_Lv4_A"])
    entries = [
        (mw["B_MaterialWorkshop_Lv4_A"], 18.6, 3.1),
        (cw["B_CraftWorkshop_Lv4_A"],    18.6, 3.1),
        (mt["B_MilkTeaShop_Lv4_B"],      18.6, 3.2),
        (cs["B_ConvenienceStore_Lv4_A"], 16.4, 3.0),
    ]
    render_4views_sheet(entries, "Preview_Batch2_4Views.png", cell=420)


def render_day_night():
    clear_scene()
    mw = load_objects_from(PACK2_DIR, "Pack2_B_MaterialWorkshop.blend", ["B_MaterialWorkshop_Lv4_A"])
    cw = load_objects_from(PACK2_DIR, "Pack2_B_CraftWorkshop.blend",    ["B_CraftWorkshop_Lv4_A"])
    mt = load_objects_from(PACK2_DIR, "Pack2_B_MilkTeaShop.blend",      ["B_MilkTeaShop_Lv4_B"])
    cs = load_objects_from(PACK2_DIR, "Pack2_B_ConvenienceStore.blend", ["B_ConvenienceStore_Lv4_A"])
    b2 = load_objects_from(PACK2_DIR, "Pack2_Batch2_PropsAndAcc.blend", [
        "A_Hat_Artisan", "A_Prop_Artisan_Palette",
        "A_Hat_Patissier", "A_Prop_Patissier_MilkTea",
        "A_Prop_Clerk_Abacus",
        "E_Prop_MilkTeaStandee", "E_Lamp_BoutiquePost", "E_Prop_BazaarStall",
    ])
    p_acc = load_objects_from(PACK2_DIR, "Pack2_Pilot_PropsAndAcc.blend", [
        "A_Hat_Clerk", "E_Lamp_CommercialString",
    ])
    p1_acc = load_objects_from(PACK1_DIR, "Pack1_Accessories.blend", [
        "A_Hat_Hardhat", "A_Prop_Lumber_Axe",
    ])
    roads = load_objects_from(PACK1_DIR, "Pack1_Roads.blend", ["E_Road_CreamPlaza_Straight", "E_Road_WarmBrick_Straight"])
    trees = load_objects_from(PACK1_DIR, "Pack1_Greenery.blend", ["E_Tree_SakuraBloom", "E_Tree_RoundOak"])

    accs = {}
    accs.update(b2)
    accs.update(p_acc)
    accs.update(p1_acc)

    # Commercial & Workshop Avenue row (y = +4.3)
    place(mw["B_MaterialWorkshop_Lv4_A"], (-12.2, 4.3, 0.0), 0.0)
    place(cw["B_CraftWorkshop_Lv4_A"],    ( -3.8, 4.3, 0.0), 0.0)
    place(mt["B_MilkTeaShop_Lv4_B"],      (  4.6, 4.3, 0.0), 0.0)
    place(cs["B_ConvenienceStore_Lv4_A"], ( 12.0, 4.3, 0.0), 0.0)

    # 2.0m Plaza Boulevard along y = 0.0
    for idx, gx in enumerate(range(-16, 18, 2)):
        place(roads["E_Road_CreamPlaza_Straight"], (float(gx), 0.0, 0.0), 90.0, duplicate=(idx != 0))

    # Batch 2 Commercial street props in foreground
    place(b2["E_Lamp_BoutiquePost"],   (-8.0, -1.5, 0.0), 0.0)
    place(b2["E_Lamp_BoutiquePost"],   ( 0.4, -1.5, 0.0), 0.0, duplicate=True)
    place(b2["E_Lamp_BoutiquePost"],   ( 8.6, -1.5, 0.0), 0.0, duplicate=True)
    place(b2["E_Prop_MilkTeaStandee"], ( 3.4, -2.0, 0.0), -18.0)
    place(b2["E_Prop_BazaarStall"],    ( 11.4, -2.6, 0.0), 16.0)
    place(b2["E_Prop_BazaarStall"],    ( -3.6, -2.6, 0.0), -12.0, duplicate=True)
    place(p_acc["E_Lamp_CommercialString"], (0.4, 0.0, 0.0), 90.0)

    place(trees["E_Tree_RoundOak"],    (-16.8, 4.4, 0.0), 20.0)
    place(trees["E_Tree_SakuraBloom"], ( 15.8, 4.4, 0.0), -18.0)

    # 1.0m Tuanzis wearing matching professions!
    spawn_tuanzi(accs, (-11.6, 0.0, 0.08), -12.0, "A_Hat_Hardhat",   "A_Prop_Lumber_Axe")
    spawn_tuanzi(accs, ( -3.4, 0.0, 0.08),  10.0, "A_Hat_Artisan",   "A_Prop_Artisan_Palette")
    spawn_tuanzi(accs, (  4.8, 0.0, 0.08),  -8.0, "A_Hat_Patissier", "A_Prop_Patissier_MilkTea")
    spawn_tuanzi(accs, ( 11.8, 0.0, 0.08),  14.0, "A_Hat_Clerk",     "A_Prop_Clerk_Abacus")

    tmp_path = os.path.join(PACK2_PREVIEW_DIR, "_tmp_shot.png")
    dw, dh = 960, 600
    sheet = np.zeros((dh, dw * 2, 4), dtype=np.float32)

    day_objs, cam_d = setup_studio(floor_radius=55.0, night_mode=False)
    aim_camera(cam_d, (0.0, -35.5, 16.0), (0.0, 1.4, 2.2), lens=38.0)
    sheet[:, 0:dw, :] = render_to_numpy(dw, dh, tmp_path)

    for o in day_objs:
        bpy.data.objects.remove(o, do_unlink=True)
    night_objs, cam_n = setup_studio(floor_radius=55.0, night_mode=True)
    for lp_pos, lp_col, lp_en in [
        ((-12.2, 2.2, 2.8), (1.0, 0.80, 0.42), 360),
        (( -3.8, 2.2, 2.8), (1.0, 0.84, 0.48), 360),
        ((  4.6, 2.2, 2.8), (1.0, 0.84, 0.50), 380),
        (( 12.0, 2.2, 2.8), (1.0, 0.84, 0.46), 360),
        (( -8.0, -1.5, 2.8), (1.0, 0.84, 0.46), 340),
        ((  0.4, -1.5, 2.8), (1.0, 0.84, 0.46), 360),
        ((  8.6, -1.5, 2.8), (1.0, 0.84, 0.46), 340),
    ]:
        ld = bpy.data.lights.new("_Batch2NightPt", type='POINT')
        ld.energy = lp_en
        ld.color = lp_col
        ld.shadow_soft_size = 0.65
        lo = bpy.data.objects.new("_Batch2NightPt", ld)
        bpy.context.scene.collection.objects.link(lo)
        lo.location = lp_pos
    aim_camera(cam_n, (0.0, -35.5, 16.0), (0.0, 1.4, 2.2), lens=38.0)
    sheet[:, dw:dw * 2, :] = render_to_numpy(dw, dh, tmp_path)

    save_pack2_sheet_png(sheet, "Preview_Batch2_Commerce_DayNight.png")
    if os.path.exists(tmp_path):
        os.remove(tmp_path)


def main():
    print(f"=== Pack2 Batch 2 Showcase Suite ({VERSION}) ===")
    render_4views()
    render_day_night()
    print(f"[Done] Batch 2 4-Views & Day/Night Commerce Panorama ({VERSION}) complete!")


if __name__ == "__main__":
    main()
