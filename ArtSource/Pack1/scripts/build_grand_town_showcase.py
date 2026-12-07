"""
S3 v2.0 Grand Town Showcase — Assembles ALL 5 Building Families (Lv1-Lv4 mix) +
Multiple 2m Road Styles + Street Lamps + Greenery + Flowers + Street Props + Natural Terrain +
ALL 10 Costumed Profession Tuanzis into ONE Day & Night Panorama!

Run via:
  D:\blender\blender.exe --background --python-exit-code 1 --python build_grand_town_showcase.py
"""
import os
import sys
import math
import numpy as np
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack1_common import (
    VERSION, PACK_DIR, PREVIEW_DIR,
    clear_scene, append_tuanzi_reference,
    setup_studio, aim_camera, render_to_numpy, save_sheet_png,
)

SOCKET_HEAD   = ( 0.000,  0.000, 1.000)
SOCKET_HAND_R = (-0.242, -0.004, 0.232)
SOCKET_BACK   = ( 0.000,  0.155, 0.255)


def load_objects_from(blend_name, obj_names):
    path = os.path.join(PACK_DIR, blend_name)
    with bpy.data.libraries.load(path, link=False) as (df, dt):
        dt.objects = [n for n in df.objects if n in obj_names]
    out = {}
    for o in dt.objects:
        if o is not None:
            bpy.context.scene.collection.objects.link(o)
            o.hide_render = False
            out[o.name] = o
    return out


def place(obj, loc, rot_z=0.0, duplicate=False):
    target = obj
    if duplicate:
        target = obj.copy()
        target.data = obj.data
        bpy.context.scene.collection.objects.link(target)
    target.location = loc
    target.rotation_euler = (0, 0, math.radians(rot_z))
    target.hide_render = False
    return target


def main():
    print(f"=== Rendering S3 v2.0 Grand Town Day/Night Panorama ({VERSION}) ===")
    clear_scene()

    # Load Hero Buildings across ALL 5 building families!
    mush = load_objects_from("Pack1_Pilot_MushroomCottage.blend", ["B_MushroomCottage_Lv2_A", "B_MushroomCottage_Lv4_C"])
    lumb = load_objects_from("Pack1_B_LumberCamp.blend", ["B_LumberCamp_Lv4_C"])
    bake = load_objects_from("Pack1_B_CozyBakery.blend", ["B_CozyBakery_Lv4_A", "B_CozyBakery_Lv3_B"])
    farm = load_objects_from("Pack1_B_WheatFarm.blend", ["B_WheatFarm_Lv4_A"])
    plaz = load_objects_from("Pack1_B_TownPlaza.blend", ["B_TownPlaza_Lv4_A"])

    # Load Roads, Lamps, Greenery, Flowers, Props, Terrain
    roads = load_objects_from("Pack1_Roads.blend", [
        "E_Road_Cobble_Straight", "E_Road_Cobble_T", "E_Road_Cobble_Cross", "E_Road_Cobble_Corner",
        "E_Road_WarmBrick_Straight", "E_Road_CreamPlaza_Straight",
    ])
    lamps = load_objects_from("Pack1_Lamps.blend", [
        "E_Lamp_IronVintage", "E_Lamp_MushroomGlow", "E_Lamp_DoublePlaza",
        "E_Lamp_TuanziSprout", "E_Lamp_FestivalArch", "E_Lamp_SakuraBranch",
    ])
    trees = load_objects_from("Pack1_Greenery.blend", [
        "E_Tree_PineTall", "E_Tree_SakuraBloom", "E_Tree_AutumnMaple",
        "E_Tree_AppleFruit", "E_Tree_WeepingWillow", "E_Bush_TrimmedHedge",
    ])
    flowers = load_objects_from("Pack1_Flowers.blend", [
        "E_Flower_TulipBed", "E_Flower_Archway", "E_Flower_SunflowerCluster",
        "E_Flower_LavenderRow", "E_Flower_StonePlanter",
    ])
    props = load_objects_from("Pack1_StreetProps.blend", [
        "E_Prop_ParkBench", "E_Prop_WishingWell", "E_Prop_SwingSet",
        "E_Prop_MailboxPost", "E_Prop_MarketCart", "E_Prop_CandyKiosk",
    ])
    terrain = load_objects_from("Pack1_Terrain.blend", [
        "E_Terrain_CrystalOre", "E_Terrain_LilyPond", "E_Terrain_BrookBridge", "E_Terrain_MushroomGrove",
    ])
    accs = load_objects_from("Pack1_Accessories.blend", [
        "A_Hat_Farmer", "A_Prop_Farmer_Wheat",
        "A_Hat_Hardhat", "A_Prop_Lumber_Axe",
        "A_Hat_Chef", "A_Prop_Chef_Bread",
        "A_Hat_Mayor", "A_Prop_Mayor_Bell",
        "A_Hat_Citizen", "A_Prop_Citizen_Mug",
        "A_Hat_Merchant", "A_Prop_Merchant_Pack",
        "A_Hat_Shopper", "A_Prop_Shopper_Bag",
        "A_Hat_Gardener", "A_Prop_Gardener_Can",
        "A_Hat_Miner", "A_Prop_Miner_Pickaxe",
        "A_Hat_Postman", "A_Prop_Postman_Satchel",
    ])

    # --- TOWN LAYOUT ---
    # Back Row (North side of Main Boulevard at y = +5.2):
    place(farm["B_WheatFarm_Lv4_A"],       (-14.5,  6.2, 0.0),  0)
    place(bake["B_CozyBakery_Lv4_A"],      ( -7.0,  5.2, 0.0),  0)
    place(plaz["B_TownPlaza_Lv4_A"],       (  0.0,  6.2, 0.0),  0)
    place(mush["B_MushroomCottage_Lv4_C"], (  7.0,  5.2, 0.0),  0)
    place(lumb["B_LumberCamp_Lv4_C"],      ( 13.8,  5.2, 0.0),  0)

    # Secondary charming buildings flanking south corners
    place(mush["B_MushroomCottage_Lv2_A"], (-12.5, -5.8, 0.0), 15)
    place(bake["B_CozyBakery_Lv3_B"],      ( 12.5, -5.8, 0.0), -15)

    # Main East-West 2.0m Boulevard at y = 0.0 (-16..+16) + North-South Plaza Avenue at x = 0.0!
    c_str = roads["E_Road_Cobble_Straight"]
    c_t   = roads["E_Road_Cobble_T"]
    b_str = roads["E_Road_WarmBrick_Straight"]
    p_str = roads["E_Road_CreamPlaza_Straight"]
    first_c = True
    for gx in range(-16, 18, 2):
        if gx == 0:
            place(c_t, (0.0, 0.0, 0.0), 0)
        elif abs(gx) <= 4:
            place(p_str, (float(gx), 0.0, 0.0), 90, duplicate=(gx != -4))
        else:
            place(c_str, (float(gx), 0.0, 0.0), 90, duplicate=(not first_c))
            first_c = False
    place(b_str, (0.0, -2.0, 0.0), 0)
    place(b_str, (0.0, -4.0, 0.0), 0, duplicate=True)
    place(b_str, (0.0, -6.0, 0.0), 0, duplicate=True)
    # Hide unused road pieces
    for k in ("E_Road_Cobble_Cross", "E_Road_Cobble_Corner"):
        roads[k].hide_render = True

    # Street Lamps lining the boulevard!
    place(lamps["E_Lamp_FestivalArch"], ( 0.0, -3.4, 0.0), 0)
    place(lamps["E_Lamp_DoublePlaza"],  (-4.2, -1.5, 0.0), 0)
    place(lamps["E_Lamp_DoublePlaza"],  ( 4.2, -1.5, 0.0), 0, duplicate=True)
    place(lamps["E_Lamp_IronVintage"],  (-9.2, -1.5, 0.0), 180)
    place(lamps["E_Lamp_IronVintage"],  ( 9.2, -1.5, 0.0), 180, duplicate=True)
    place(lamps["E_Lamp_MushroomGlow"], ( 6.4, -1.6, 0.0), 20)
    place(lamps["E_Lamp_TuanziSprout"], (-6.4, -1.6, 0.0), 0)
    place(lamps["E_Lamp_SakuraBranch"], ( 2.4, -5.2, 0.0), -20)

    # Lush Trees framing the town skyline!
    place(trees["E_Tree_SakuraBloom"],   (-10.2,  5.6, 0.0), 20)
    place(trees["E_Tree_PineTall"],      ( 17.8,  5.6, 0.0), 0)
    place(trees["E_Tree_AutumnMaple"],   (-18.8,  4.8, 0.0), 15)
    place(trees["E_Tree_AppleFruit"],    (-16.2, -3.5, 0.0), 30)
    place(trees["E_Tree_WeepingWillow"], ( 17.2, -2.8, 0.0), -15)
    place(trees["E_Tree_SakuraBloom"],   ( 10.2,  5.6, 0.0), -40, duplicate=True)
    place(trees["E_Bush_TrimmedHedge"],  (-3.2,  1.6, 0.0), 0)
    place(trees["E_Bush_TrimmedHedge"],  ( 3.2,  1.6, 0.0), 0, duplicate=True)

    # Flowers, Street Props & Natural Water/Crystal Features in the foreground park!
    place(flowers["E_Flower_Archway"],          ( 0.0, -5.8, 0.0), 0)
    place(flowers["E_Flower_SunflowerCluster"], (-11.2, -1.8, 0.0), 12)
    place(flowers["E_Flower_LavenderRow"],      (-2.6, -2.2, 0.0), 0)
    place(flowers["E_Flower_TulipBed"],         ( 2.6, -2.2, 0.0), 0)
    place(flowers["E_Flower_StonePlanter"],     (-2.2, -5.6, 0.0), 0)

    place(props["E_Prop_ParkBench"],    (-5.2, -2.6, 0.0), 0)
    place(props["E_Prop_CandyKiosk"],   ( 5.2, -3.4, 0.0), -12)
    place(props["E_Prop_MarketCart"],   (-8.0, -3.8, 0.0), 24)
    place(props["E_Prop_SwingSet"],     (-4.8, -5.6, 0.0), 14)
    place(props["E_Prop_WishingWell"],  ( 8.6, -3.8, 0.0), -18)
    place(props["E_Prop_MailboxPost"],  ( 1.9, -1.6, 0.0), -10)

    place(terrain["E_Terrain_LilyPond"],      ( 5.4, -6.4, 0.0), 0)
    place(terrain["E_Terrain_CrystalOre"],    ( 15.2, -1.6, 0.0), -25)
    place(terrain["E_Terrain_MushroomGrove"], ( 9.2, -6.2, 0.0), 18)
    place(terrain["E_Terrain_BrookBridge"],   (-8.8, -6.6, 0.0), 15)

    # Spawn ALL 10 COSTUMED PROFESSION TUANZIS strolling & working in the town!
    tuanzi_cast = [
        ((-12.2,  0.0, 0.08), -12, "A_Hat_Farmer",   "A_Prop_Farmer_Wheat",    "hand_r"),
        (( 12.2,  0.0, 0.08),  14, "A_Hat_Hardhat",  "A_Prop_Lumber_Axe",      "hand_r"),
        (( -6.6,  0.1, 0.08),  -8, "A_Hat_Chef",     "A_Prop_Chef_Bread",      "hand_r"),
        ((  0.0,  0.2, 0.08),   0, "A_Hat_Mayor",    "A_Prop_Mayor_Bell",      "hand_r"),
        ((  7.2,  0.1, 0.08),  10, "A_Hat_Citizen",  "A_Prop_Citizen_Mug",     "hand_r"),
        (( -3.6, -0.1, 0.08), -22, "A_Hat_Merchant", "A_Prop_Merchant_Pack",   "back"),
        (( -5.4, -0.2, 0.08),  16, "A_Hat_Shopper",  "A_Prop_Shopper_Bag",     "hand_r"),
        ((  2.4, -0.2, 0.08), -16, "A_Hat_Gardener", "A_Prop_Gardener_Can",    "hand_r"),
        (( 13.8, -1.8, 0.08),  25, "A_Hat_Miner",    "A_Prop_Miner_Pickaxe",   "hand_r"),
        ((  0.2, -4.4, 0.08),  10, "A_Hat_Postman",  "A_Prop_Postman_Satchel", "back"),
    ]
    for loc, yaw, h_name, p_name, sock in tuanzi_cast:
        rig, t_objs = append_tuanzi_reference(loc, yaw)
        sp = next((o for o in t_objs if "Sprout" in o.name), None)
        if sp:
            sp.hide_render = True
        ang = math.radians(yaw)
        ca, sa = math.cos(ang), math.sin(ang)
        def world_sock(s):
            return (loc[0] + s[0] * ca - s[1] * sa, loc[1] + s[0] * sa + s[1] * ca, loc[2] + s[2])
        place(accs[h_name], world_sock(SOCKET_HEAD), yaw)
        place(accs[p_name], world_sock(SOCKET_HAND_R if sock == "hand_r" else SOCKET_BACK), yaw)

    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")
    dw, dh = 1920, 820

    # 1) DAYTIME GRAND PANORAMA
    day_objs, cam_d = setup_studio(floor_radius=60.0, night_mode=False)
    aim_camera(cam_d, (0.0, -32.5, 16.5), (0.0, 1.5, 2.2), lens=40.0)
    day_img = render_to_numpy(dw, dh, tmp_path)
    save_sheet_png(day_img, os.path.join(PREVIEW_DIR, "Preview_S3_GrandTown_Day.png"))

    # 2) NIGHTTIME GLOWING GRAND PANORAMA
    for o in day_objs:
        bpy.data.objects.remove(o, do_unlink=True)
    night_objs, cam_n = setup_studio(floor_radius=60.0, night_mode=True)
    for lp_pos, lp_col, lp_en in [
        ((-4.2, -1.5, 2.8), (1.0, 0.82, 0.44), 380),
        (( 4.2, -1.5, 2.8), (1.0, 0.82, 0.44), 380),
        ((-9.2, -1.5, 2.6), (1.0, 0.82, 0.44), 320),
        (( 9.2, -1.5, 2.6), (1.0, 0.82, 0.44), 320),
        (( 0.0, -3.4, 2.6), (1.0, 0.85, 0.48), 320),
        (( 6.4, -1.6, 2.2), (0.55, 0.98, 0.86), 280),
        ((-6.4, -1.6, 2.5), (1.0, 0.85, 0.50), 280),
        (( 0.0,  2.5, 3.2), (1.0, 0.84, 0.46), 420),
        ((-7.0,  2.5, 2.8), (1.0, 0.82, 0.44), 340),
        (( 7.0,  2.5, 2.8), (0.58, 0.96, 0.86), 340),
        ((13.8,  2.5, 2.8), (1.0, 0.82, 0.44), 320),
        ((-14.5, 3.0, 3.0), (1.0, 0.82, 0.44), 300),
    ]:
        ld = bpy.data.lights.new("_TownNightPt", type='POINT')
        ld.energy = lp_en
        ld.color = lp_col
        ld.shadow_soft_size = 0.65
        lo = bpy.data.objects.new("_TownNightPt", ld)
        bpy.context.scene.collection.objects.link(lo)
        lo.location = lp_pos
    aim_camera(cam_n, (0.0, -32.5, 16.5), (0.0, 1.5, 2.2), lens=40.0)
    night_img = render_to_numpy(dw, dh, tmp_path)
    save_sheet_png(night_img, os.path.join(PREVIEW_DIR, "Preview_S3_GrandTown_Night.png"))

    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] S3 v2.0 Grand Town Day & Night Panoramas ({VERSION}) complete!")


if __name__ == "__main__":
    main()
