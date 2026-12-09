"""
Art_Pack2 Batch 1 Verification Showcase — 4-Views + Farm/Mine Day & Night Panorama
for 《唐唐笨笨团团镇》.

Loads all 4 Batch 1 buildings (Warehouse, StoneQuarry, StrawberryOrchard, DairyRanch),
Batch 1 Cowboy accessories + Pack1 Miner/Farmer accessories, Batch 1 street props,
and Pack1 roads/greenery to render:
  1. Preview_Batch1_4Views.png           (4x4 Front, 3/4, Side, Back across all 4 buildings)
  2. Preview_Batch1_FarmMine_DayNight.png (Day vs Night panoramic town district comparison)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_batch1_showcase.py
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
    wh = load_objects_from(PACK2_DIR, "Pack2_B_TuanziWarehouse.blend",   ["B_TuanziWarehouse_Lv4_A"])
    sq = load_objects_from(PACK2_DIR, "Pack2_B_StoneQuarry.blend",       ["B_StoneQuarry_Lv4_B"])
    so = load_objects_from(PACK2_DIR, "Pack2_B_StrawberryOrchard.blend", ["B_StrawberryOrchard_Lv4_A"])
    dr = load_objects_from(PACK2_DIR, "Pack2_B_DairyRanch.blend",        ["B_DairyRanch_Lv4_A"])
    entries = [
        (wh["B_TuanziWarehouse_Lv4_A"],   16.2, 3.0),
        (sq["B_StoneQuarry_Lv4_B"],       16.2, 2.9),
        (so["B_StrawberryOrchard_Lv4_A"], 20.0, 3.2),
        (dr["B_DairyRanch_Lv4_A"],        20.0, 3.3),
    ]
    render_4views_sheet(entries, "Preview_Batch1_4Views.png", cell=420)


def render_day_night():
    clear_scene()
    wh = load_objects_from(PACK2_DIR, "Pack2_B_TuanziWarehouse.blend",   ["B_TuanziWarehouse_Lv4_A"])
    sq = load_objects_from(PACK2_DIR, "Pack2_B_StoneQuarry.blend",       ["B_StoneQuarry_Lv4_B"])
    so = load_objects_from(PACK2_DIR, "Pack2_B_StrawberryOrchard.blend", ["B_StrawberryOrchard_Lv4_A"])
    dr = load_objects_from(PACK2_DIR, "Pack2_B_DairyRanch.blend",        ["B_DairyRanch_Lv4_A"])
    p2 = load_objects_from(PACK2_DIR, "Pack2_Batch1_PropsAndAcc.blend", [
        "A_Hat_Cowboy", "A_Prop_Cowboy_MilkBucket",
        "E_Prop_FarmWaterwheel", "E_Prop_RanchFence", "E_Prop_MineCartRail", "E_Prop_OreCrateCart",
    ])
    p1_acc = load_objects_from(PACK1_DIR, "Pack1_Accessories.blend", [
        "A_Hat_Miner", "A_Prop_Miner_Pickaxe", "A_Hat_Farmer", "A_Prop_Farmer_Wheat",
        "A_Hat_Hardhat", "A_Prop_Lumber_Axe",
    ])
    roads = load_objects_from(PACK1_DIR, "Pack1_Roads.blend", ["E_Road_Cobble_Straight", "E_Road_Boardwalk_Straight"])
    trees = load_objects_from(PACK1_DIR, "Pack1_Greenery.blend", ["E_Tree_AppleFruit", "E_Tree_PineTall"])
    lamps = load_objects_from(PACK1_DIR, "Pack1_Lamps.blend", ["E_Lamp_WoodLantern", "E_Lamp_MushroomGlow"])

    accs = {}
    accs.update(p2)
    accs.update(p1_acc)

    # Back row of all 4 Batch 1 buildings along northern road (y = +5.2 / +4.2)
    place(so["B_StrawberryOrchard_Lv4_A"], (-11.6, 5.2, 0.0), 0.0)
    place(dr["B_DairyRanch_Lv4_A"],        ( -3.0, 5.2, 0.0), 0.0)
    place(wh["B_TuanziWarehouse_Lv4_A"],   (  4.6, 4.2, 0.0), 0.0)
    place(sq["B_StoneQuarry_Lv4_B"],       ( 11.2, 4.2, 0.0), 0.0)

    # 2.0m Country Cobble Road along y = 0.0
    for idx, gx in enumerate(range(-16, 18, 2)):
        place(roads["E_Road_Cobble_Straight"], (float(gx), 0.0, 0.0), 90.0, duplicate=(idx != 0))

    # Batch 1 Farm & Mine street props in foreground
    place(p2["E_Prop_FarmWaterwheel"], (-10.2, -2.5, 0.0), -18.0)
    place(p2["E_Prop_RanchFence"],     ( -4.2, -2.2, 0.0),   0.0)
    place(p2["E_Prop_RanchFence"],     ( -2.0, -2.2, 0.0),   0.0, duplicate=True)
    place(p2["E_Prop_OreCrateCart"],   (  4.2, -2.2, 0.0),  15.0)
    place(p2["E_Prop_MineCartRail"],   ( 10.6, -2.5, 0.0), -15.0)

    place(lamps["E_Lamp_WoodLantern"],  (-6.8, -1.5, 0.0), 0.0)
    place(lamps["E_Lamp_WoodLantern"],  ( 1.4, -1.5, 0.0), 0.0, duplicate=True)
    place(lamps["E_Lamp_MushroomGlow"], ( 7.8, -1.5, 0.0), 0.0)
    place(trees["E_Tree_AppleFruit"],   (-16.4, 4.8, 0.0), 20.0)
    place(trees["E_Tree_PineTall"],     ( 15.6, 4.8, 0.0), -15.0)

    # 1.0m Tuanzis in matching professions!
    spawn_tuanzi(accs, (-11.2, 0.0, 0.08), -12.0, "A_Hat_Farmer",  "A_Prop_Farmer_Wheat")
    spawn_tuanzi(accs, ( -2.8, 0.0, 0.08),  10.0, "A_Hat_Cowboy",  "A_Prop_Cowboy_MilkBucket")
    spawn_tuanzi(accs, (  4.6, 0.0, 0.08),  -8.0, "A_Hat_Hardhat", "A_Prop_Lumber_Axe")
    spawn_tuanzi(accs, ( 10.8, 0.0, 0.08),  16.0, "A_Hat_Miner",   "A_Prop_Miner_Pickaxe")

    tmp_path = os.path.join(PACK2_PREVIEW_DIR, "_tmp_shot.png")
    dw, dh = 960, 600
    sheet = np.zeros((dh, dw * 2, 4), dtype=np.float32)

    day_objs, cam_d = setup_studio(floor_radius=55.0, night_mode=False)
    aim_camera(cam_d, (0.0, -34.5, 16.5), (0.0, 1.5, 2.2), lens=38.0)
    sheet[:, 0:dw, :] = render_to_numpy(dw, dh, tmp_path)

    for o in day_objs:
        bpy.data.objects.remove(o, do_unlink=True)
    night_objs, cam_n = setup_studio(floor_radius=55.0, night_mode=True)
    for lp_pos, lp_col, lp_en in [
        ((-11.6, 2.2, 3.0), (1.0, 0.84, 0.46), 360),
        (( -3.0, 2.2, 3.0), (1.0, 0.84, 0.46), 360),
        ((  4.6, 2.0, 2.8), (1.0, 0.82, 0.44), 340),
        (( 11.2, 2.2, 3.2), (0.56, 0.98, 0.86), 420),
        (( -6.8, -1.5, 2.6), (1.0, 0.82, 0.44), 320),
        ((  1.4, -1.5, 2.6), (1.0, 0.82, 0.44), 320),
        ((  7.8, -1.5, 2.4), (0.56, 0.98, 0.86), 300),
    ]:
        ld = bpy.data.lights.new("_Batch1NightPt", type='POINT')
        ld.energy = lp_en
        ld.color = lp_col
        ld.shadow_soft_size = 0.65
        lo = bpy.data.objects.new("_Batch1NightPt", ld)
        bpy.context.scene.collection.objects.link(lo)
        lo.location = lp_pos
    aim_camera(cam_n, (0.0, -34.5, 16.5), (0.0, 1.5, 2.2), lens=38.0)
    sheet[:, dw:dw * 2, :] = render_to_numpy(dw, dh, tmp_path)

    save_pack2_sheet_png(sheet, "Preview_Batch1_FarmMine_DayNight.png")
    if os.path.exists(tmp_path):
        os.remove(tmp_path)


def main():
    print(f"=== Pack2 Batch 1 Showcase Suite ({VERSION}) ===")
    render_4views()
    render_day_night()
    print(f"[Done] Batch 1 4-Views & Day/Night Farm/Mine Panorama ({VERSION}) complete!")


if __name__ == "__main__":
    main()
