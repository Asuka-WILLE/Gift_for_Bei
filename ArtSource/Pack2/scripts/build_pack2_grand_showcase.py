"""
Art_Pack2 Batch 3 Verification & Full 12-Building Pack2 Grand Town Panorama (Day & Night)
for 《唐唐笨笨团团镇》.

Renders:
  1. Preview_Batch3_4Views.png          (2x4 Front, 3/4, Side, Back for CreamApartment & WarmCanteen)
  2. Preview_Pack2_GrandTown_Day.png    (1600x900 Full 12-Building Pack2 Mid-Tier Town — Daytime)
  3. Preview_Pack2_GrandTown_Night.png  (1600x900 Full 12-Building Pack2 Mid-Tier Town — Night Glow)
  4. Preview_Pack2_GrandTown_DayNight.png (Side-by-side 1920x600 Day vs Night Hero Showcase)

Showcases ALL 12 Pack2 Buildings + ALL 12 Pack2 New Profession Accessories on 1.0m Tuanzis +
ALL Pack2 Complementary Street Props + Pack1 Roads & Greenery together!

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_pack2_grand_showcase.py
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


def spawn_tuanzi(accs, loc, yaw_deg, hat_name=None, hand_name=None, back_name=None):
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


def render_batch3_4views():
    clear_scene()
    ca = load_objects_from(PACK2_DIR, "Pack2_B_CreamApartment.blend", ["B_CreamApartment_Lv4_A"])
    wc = load_objects_from(PACK2_DIR, "Pack2_B_WarmCanteen.blend",    ["B_WarmCanteen_Lv4_A"])
    entries = [
        (ca["B_CreamApartment_Lv4_A"], 19.2, 3.4),
        (wc["B_WarmCanteen_Lv4_A"],    19.8, 3.4),
    ]
    render_4views_sheet(entries, "Preview_Batch3_4Views.png", cell=440)


def render_grand_town_panorama():
    clear_scene()

    # Load ALL 12 Pack2 Mid-Tier Buildings (Lv4 Hero variants with lively A/B/C/D mix)
    b_ri = load_objects_from(PACK2_DIR, "Pack2_B_ResearchInstitute.blend", ["B_ResearchInstitute_Lv4_A"])
    b_cc = load_objects_from(PACK2_DIR, "Pack2_B_CornerCafe.blend",        ["B_CornerCafe_Lv4_A"])
    b_wh = load_objects_from(PACK2_DIR, "Pack2_B_TuanziWarehouse.blend",   ["B_TuanziWarehouse_Lv4_A"])
    b_sq = load_objects_from(PACK2_DIR, "Pack2_B_StoneQuarry.blend",       ["B_StoneQuarry_Lv4_A"])
    b_so = load_objects_from(PACK2_DIR, "Pack2_B_StrawberryOrchard.blend", ["B_StrawberryOrchard_Lv4_A"])
    b_dr = load_objects_from(PACK2_DIR, "Pack2_B_DairyRanch.blend",        ["B_DairyRanch_Lv4_A"])
    b_mw = load_objects_from(PACK2_DIR, "Pack2_B_MaterialWorkshop.blend",  ["B_MaterialWorkshop_Lv4_A"])
    b_cw = load_objects_from(PACK2_DIR, "Pack2_B_CraftWorkshop.blend",     ["B_CraftWorkshop_Lv4_A"])
    b_mt = load_objects_from(PACK2_DIR, "Pack2_B_MilkTeaShop.blend",       ["B_MilkTeaShop_Lv4_B"])
    b_cs = load_objects_from(PACK2_DIR, "Pack2_B_ConvenienceStore.blend",  ["B_ConvenienceStore_Lv4_A"])
    b_ca = load_objects_from(PACK2_DIR, "Pack2_B_CreamApartment.blend",    ["B_CreamApartment_Lv4_A"])
    b_wc = load_objects_from(PACK2_DIR, "Pack2_B_WarmCanteen.blend",       ["B_WarmCanteen_Lv4_A"])

    # Load ALL Pack2 Accessories & Street Props across Pilot + Batch 1 + Batch 2 + Batch 3
    p0 = load_objects_from(PACK2_DIR, "Pack2_Pilot_PropsAndAcc.blend", [
        "A_Hat_Scholar", "A_Prop_Scholar_Flask", "A_Prop_Scholar_Blueprint",
        "A_Hat_Clerk", "A_Prop_Clerk_Tray",
        "E_Prop_CafeUmbrellaSet", "E_Prop_DessertSignboard", "E_Lamp_CommercialString",
    ])
    p1 = load_objects_from(PACK2_DIR, "Pack2_Batch1_PropsAndAcc.blend", [
        "A_Hat_Cowboy", "A_Prop_Cowboy_MilkBucket",
        "E_Prop_FarmWaterwheel", "E_Prop_RanchFence", "E_Prop_MineCartRail", "E_Prop_OreCrateCart",
    ])
    p2 = load_objects_from(PACK2_DIR, "Pack2_Batch2_PropsAndAcc.blend", [
        "A_Hat_Artisan", "A_Prop_Artisan_Palette",
        "A_Hat_Patissier", "A_Prop_Patissier_MilkTea",
        "A_Prop_Clerk_Abacus",
        "E_Prop_MilkTeaStandee", "E_Lamp_BoutiquePost", "E_Prop_BazaarStall",
    ])
    p3 = load_objects_from(PACK2_DIR, "Pack2_Batch3_Props.blend", [
        "E_Prop_CanteenPicnicTable", "E_Prop_ApartmentBoard", "E_Lamp_CanteenLanternPost",
    ])
    p1_acc = load_objects_from(PACK1_DIR, "Pack1_Accessories.blend", [
        "A_Hat_Miner", "A_Prop_Miner_Pickaxe",
    ])
    roads = load_objects_from(PACK1_DIR, "Pack1_Roads.blend", ["E_Road_CreamPlaza_Straight", "E_Road_Cobble_Straight"])
    trees = load_objects_from(PACK1_DIR, "Pack1_Greenery.blend", ["E_Tree_SakuraBloom", "E_Tree_RoundOak"])

    accs = {}
    accs.update(p0)
    accs.update(p1)
    accs.update(p2)
    accs.update(p1_acc)

    # -----------------------------------------------------------------------
    # GRAND 2-ROW TOWN LAYOUT (12 Pack2 Mid-Tier Buildings — Zero Overlap!)
    # Back Row (y = +11.2): Industry, Farm, Science & Residence (6 buildings)
    # -----------------------------------------------------------------------
    place(b_sq["B_StoneQuarry_Lv4_A"],       (-22.0, 11.2, 0.0), 0.0)
    place(b_mw["B_MaterialWorkshop_Lv4_A"],  (-14.0, 11.2, 0.0), 0.0)
    place(b_ri["B_ResearchInstitute_Lv4_A"], ( -5.0, 11.2, 0.0), 0.0)
    place(b_ca["B_CreamApartment_Lv4_A"],    (  4.5, 11.2, 0.0), 0.0)
    place(b_so["B_StrawberryOrchard_Lv4_A"], ( 14.0, 11.6, 0.0), 0.0)
    place(b_dr["B_DairyRanch_Lv4_A"],        ( 23.0, 11.6, 0.0), 0.0)

    # -----------------------------------------------------------------------
    # Front Row (y = -2.2): Food, Drink, Craft & Commerce Boulevard (6 buildings)
    # -----------------------------------------------------------------------
    place(b_wh["B_TuanziWarehouse_Lv4_A"],   (-21.5, -2.2, 0.0), 0.0)
    place(b_cw["B_CraftWorkshop_Lv4_A"],     (-13.5, -2.2, 0.0), 0.0)
    place(b_wc["B_WarmCanteen_Lv4_A"],       ( -4.2, -1.6, 0.0), 0.0)
    place(b_mt["B_MilkTeaShop_Lv4_B"],       (  5.0, -2.2, 0.0), 0.0)
    place(b_cc["B_CornerCafe_Lv4_A"],        ( 13.0, -2.2, 0.0), 0.0)
    place(b_cs["B_ConvenienceStore_Lv4_A"],  ( 20.5, -2.2, 0.0), 0.0)

    # Central Boulevard (y = +5.2) & Foreground Promenade (y = -7.6)
    first_plaza = True
    for gx in range(-26, 28, 2):
        place(roads["E_Road_CreamPlaza_Straight"], (float(gx),  5.2, 0.0), 90.0, duplicate=(not first_plaza))
        first_plaza = False
        place(roads["E_Road_CreamPlaza_Straight"], (float(gx), -7.6, 0.0), 90.0, duplicate=True)

    # Street Props & Lamps framing the foreground & boulevard
    place(p0["E_Lamp_CommercialString"],  (  0.0, -7.6, 0.0), 90.0)
    place(p0["E_Lamp_CommercialString"],  ( 10.0, -7.6, 0.0), 90.0, duplicate=True)
    place(p2["E_Lamp_BoutiquePost"],      (-10.0, -9.2, 0.0), 0.0)
    place(p2["E_Lamp_BoutiquePost"],      (  5.0, -9.2, 0.0), 0.0, duplicate=True)
    place(p2["E_Lamp_BoutiquePost"],      ( 17.5, -9.2, 0.0), 0.0, duplicate=True)
    place(p3["E_Lamp_CanteenLanternPost"],( -4.2, -9.2, 0.0), 0.0)
    place(p3["E_Prop_CanteenPicnicTable"],( -6.8, -9.8, 0.0), 0.0)
    place(p3["E_Prop_ApartmentBoard"],    (  1.2,  3.8, 0.0), 0.0)
    place(p0["E_Prop_CafeUmbrellaSet"],   ( 13.0, -9.8, 0.0), 0.0)
    place(p0["E_Prop_DessertSignboard"],  (  9.2, -9.2, 0.0), -18.0)
    place(p2["E_Prop_MilkTeaStandee"],    (  3.2, -9.2, 0.0), 15.0)
    place(p2["E_Prop_BazaarStall"],       ( 20.5, -9.8, 0.0), -12.0)
    place(p1["E_Prop_MineCartRail"],      (-22.2,  5.2, 0.0), 0.0)
    place(p1["E_Prop_OreCrateCart"],      (-18.2, -9.2, 0.0), 18.0)
    place(p1["E_Prop_FarmWaterwheel"],    ( 18.8,  5.2, 0.0), 0.0)
    place(p1["E_Prop_RanchFence"],        ( 24.5,  5.2, 0.0), 0.0)

    # Framing Pack1 trees around town perimeter
    place(trees["E_Tree_RoundOak"],    (-26.8, 11.5, 0.0), 15.0)
    place(trees["E_Tree_RoundOak"],    (-26.5, -2.5, 0.0), -20.0, duplicate=True)
    place(trees["E_Tree_SakuraBloom"], ( 27.2, 11.5, 0.0), 12.0)
    place(trees["E_Tree_SakuraBloom"], ( 25.8, -2.5, 0.0), -15.0, duplicate=True)
    place(trees["E_Tree_RoundOak"],    (  0.0, 15.8, 0.0), 25.0, duplicate=True)

    # 1.0m Tuanzis showcasing ALL 6 Mid-Tier Professions (all 12 new Pack2 accessories + Pack1 Miner)!
    spawn_tuanzi(accs, (-19.2, -7.6, 0.08), -12.0, "A_Hat_Miner",     "A_Prop_Miner_Pickaxe")
    spawn_tuanzi(accs, (-12.6, -7.6, 0.08),  10.0, "A_Hat_Artisan",   "A_Prop_Artisan_Palette")
    spawn_tuanzi(accs, ( -2.0, -7.6, 0.08),  -8.0, "A_Hat_Scholar",   "A_Prop_Scholar_Flask",    "A_Prop_Scholar_Blueprint")
    spawn_tuanzi(accs, (  5.2, -7.6, 0.08),  12.0, "A_Hat_Patissier", "A_Prop_Patissier_MilkTea")
    spawn_tuanzi(accs, ( 12.8, -7.6, 0.08), -10.0, "A_Hat_Clerk",     "A_Prop_Clerk_Tray")
    spawn_tuanzi(accs, ( 19.6, -7.6, 0.08),  14.0, "A_Hat_Clerk",     "A_Prop_Clerk_Abacus")
    spawn_tuanzi(accs, ( 15.8,  5.2, 0.08), -14.0, "A_Hat_Cowboy",    "A_Prop_Cowboy_MilkBucket")

    tmp_path = os.path.join(PACK2_PREVIEW_DIR, "_tmp_shot.png")

    # Render Daytime Full Panorama (1600x900)
    day_objs, cam_d = setup_studio(floor_radius=95.0, night_mode=False)
    cam_pos = (0.0, -49.0, 26.5)
    cam_tgt = (0.5, 2.2, 1.8)
    aim_camera(cam_d, cam_pos, cam_tgt, lens=35.0)
    day_img = render_to_numpy(1600, 900, tmp_path)
    save_pack2_sheet_png(day_img, "Preview_Pack2_GrandTown_Day.png")

    # Render Nighttime Full Panorama (1600x900)
    for o in day_objs:
        bpy.data.objects.remove(o, do_unlink=True)
    night_objs, cam_n = setup_studio(floor_radius=95.0, night_mode=True)

    # Warm point bounce lights across all 12 buildings & street lamps for cozy toybox night glow
    for lp_pos, lp_en in [
        ((-22.0,  8.5, 3.2), 550), ((-14.0,  8.5, 3.2), 550), (( -5.0,  8.5, 3.6), 600),
        ((  4.5,  8.5, 3.6), 650), (( 14.0,  8.5, 3.2), 550), (( 23.0,  8.5, 3.2), 550),
        ((-21.5, -5.2, 3.0), 550), ((-13.5, -5.2, 3.2), 550), (( -4.2, -5.0, 3.6), 700),
        ((  5.0, -5.2, 3.2), 620), (( 13.0, -5.2, 3.2), 580), (( 20.5, -5.2, 3.2), 580),
        ((  0.0, -7.8, 3.2), 500), (( 10.0, -7.8, 3.2), 500),
    ]:
        ld = bpy.data.lights.new("_GrandNightPt", type='POINT')
        ld.energy = lp_en
        ld.color = (1.0, 0.83, 0.46)
        ld.shadow_soft_size = 0.9
        lo = bpy.data.objects.new("_GrandNightPt", ld)
        bpy.context.scene.collection.objects.link(lo)
        lo.location = lp_pos

    aim_camera(cam_n, cam_pos, cam_tgt, lens=35.0)
    night_img = render_to_numpy(1600, 900, tmp_path)
    save_pack2_sheet_png(night_img, "Preview_Pack2_GrandTown_Night.png")

    # Side-by-side Day vs Night comparison (1920x600)
    aim_camera(cam_n, cam_pos, cam_tgt, lens=35.0)
    night_half = render_to_numpy(960, 540, tmp_path)
    for o in night_objs:
        bpy.data.objects.remove(o, do_unlink=True)
    for o in list(bpy.data.objects):
        if o.name.startswith("_GrandNightPt"):
            bpy.data.objects.remove(o, do_unlink=True)
    day_objs2, cam_d2 = setup_studio(floor_radius=95.0, night_mode=False)
    aim_camera(cam_d2, cam_pos, cam_tgt, lens=35.0)
    day_half = render_to_numpy(960, 540, tmp_path)

    side_by_side = np.concatenate([day_half, night_half], axis=1)
    save_pack2_sheet_png(side_by_side, "Preview_Pack2_GrandTown_DayNight.png")

    if os.path.exists(tmp_path):
        os.remove(tmp_path)


def main():
    print(f"=== Pack2 Batch 3 & Grand 12-Building Town Showcase ({VERSION}) ===")
    render_batch3_4views()
    render_grand_town_panorama()
    print(f"[Done] Batch 3 4-Views & Full 12-Building Grand Town Day/Night Showcase ({VERSION}) complete!")


if __name__ == "__main__":
    main()
