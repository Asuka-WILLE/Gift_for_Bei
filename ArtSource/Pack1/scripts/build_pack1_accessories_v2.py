"""
S3 v2.0 Accessories & 10-Profession Outfit Pack (23 FBXs) for 《唐唐笨笨团团镇》.

Uses the EXACT v1.4 Tuanzi socket coordinates (from build_tuanzi.py):
  - Socket_Head   = ( 0.000,  0.000, 1.000) -> 10 Profession Hats
  - Socket_Hand_R = (-0.242, -0.004, 0.232) -> 8 Handheld Profession Tools/Bags
  - Socket_Back   = ( 0.000,  0.155, 0.255) -> 2 Backpacks/Satchels (Merchant & Postman)
  - Socket_Sprout = ( 0.000,  0.000, 0.988) -> 3 Replaceable Head Plants

10 Building-Linked Professions:
  1. 农民 Farmer       (B_WheatFarm)       -> A_Hat_Farmer    + A_Prop_Farmer_Wheat (Hand_R)
  2. 伐木/建筑工 Lumber (B_LumberCamp)      -> A_Hat_Hardhat   + A_Prop_Lumber_Axe (Hand_R)
  3. 面包师 Baker      (B_CozyBakery)      -> A_Hat_Chef      + A_Prop_Chef_Bread (Hand_R)
  4. 镇长 Mayor        (B_TownPlaza)       -> A_Hat_Mayor     + A_Prop_Mayor_Bell (Hand_R)
  5. 普通市民 Citizen  (B_MushroomCottage) -> A_Hat_Citizen   + A_Prop_Citizen_Mug (Hand_R)
  6. 旅行商人 Merchant (B_TownPlaza/Shop)  -> A_Hat_Merchant  + A_Prop_Merchant_Pack (Back)
  7. 逛街顾客 Shopper  (Bakery/Plaza/Shop) -> A_Hat_Shopper   + A_Prop_Shopper_Bag (Hand_R)
  8. 园丁花匠 Gardener (Flowers/Greenery)  -> A_Hat_Gardener  + A_Prop_Gardener_Can (Hand_R)
  9. 矿工 Miner        (CrystalOre/Quarry) -> A_Hat_Miner     + A_Prop_Miner_Pickaxe (Hand_R)
 10. 邮差 Postman      (Town/Mailbox)      -> A_Hat_Postman   + A_Prop_Postman_Satchel (Back)

Run via:
  D:\blender\blender.exe --background --python-exit-code 1 --python build_pack1_accessories_v2.py
"""
import os
import sys
import math
import shutil
import numpy as np
import bpy
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack1_common import (
    VERSION, PACK_DIR, PREVIEW_DIR, VER_DIR,
    ChibiBuilder, clear_scene, ensure_palette_texture,
    export_unity_fbx, append_tuanzi_reference,
    setup_studio, aim_camera, render_to_numpy, save_sheet_png,
)

SOCKET_HEAD   = ( 0.000,  0.000, 1.000)
SOCKET_SPROUT = ( 0.000,  0.000, 0.988)
SOCKET_HAND_R = (-0.242, -0.004, 0.232)
SOCKET_BACK   = ( 0.000,  0.155, 0.255)


# ---------------------------------------------------------------------------
# 1. 10 PROFESSION HATS (Origin at Socket_Head = (0, 0, 1.000))
# ---------------------------------------------------------------------------
def build_hat_01_farmer():
    b = ChibiBuilder("A_Hat_Farmer")
    prof = [(0.20, -0.078), (0.27, -0.095), (0.38, -0.112), (0.47, -0.118), (0.49, -0.094),
            (0.46, -0.072), (0.32, -0.056), (0.26, -0.015), (0.24, 0.068), (0.19, 0.135), (0.11, 0.172), (0, 0.182)]
    b.add_lathe(prof, segs=32, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="straw_hat")
    b.add_torus(0.258, 0.026, major_segs=28, minor_segs=8, loc=(0, 0, -0.022), scale=(1.08, 0.98, 0.90), swatch="awning_red")
    bx, by, bz = 0.258, -0.100, -0.020
    b.add_sphere(0.028, loc=(bx, by, bz), u_segs=10, v_segs=8, swatch="awning_red")
    b.add_sphere((0.058, 0.026, 0.036), loc=(bx + 0.025, by - 0.044, bz + 0.010), rot_deg=(0, 12, -55), u_segs=10, v_segs=8, swatch="awning_red")
    b.add_sphere((0.058, 0.026, 0.036), loc=(bx - 0.015, by + 0.046, bz + 0.010), rot_deg=(0, -12, -55), u_segs=10, v_segs=8, swatch="awning_red")
    return b.build_object(ground_to_zero=False)


def build_hat_02_hardhat():
    b = ChibiBuilder("A_Hat_Hardhat")
    prof = [(0.26, -0.115), (0.32, -0.126), (0.35, -0.108), (0.32, -0.082), (0.305, -0.015),
            (0.270, 0.072), (0.205, 0.145), (0.110, 0.190), (0, 0.205)]
    b.add_lathe(prof, segs=32, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="hardhat_yellow")
    b.add_rounded_box((0.092, 0.34, 0.088), loc=(0, 0, 0.168), bevel=0.040, segments=3, swatch="hardhat_yellow")
    b.add_sphere((0.25, 0.18, 0.036), loc=(0, -0.275, -0.110), rot_deg=(14, 0, 0), u_segs=18, v_segs=10, swatch="hardhat_yellow")
    b.add_rounded_box((0.12, 0.035, 0.082), loc=(0, -0.285, 0.005), rot_deg=(-22, 0, 0), bevel=0.015, segments=2, swatch="white_clean")
    return b.build_object(ground_to_zero=False)


def build_hat_03_chef():
    b = ChibiBuilder("A_Hat_Chef")
    prof = [(0.22, -0.082), (0.275, -0.095), (0.285, -0.072), (0.278, 0.025), (0.288, 0.085), (0, 0.095)]
    b.add_lathe(prof, segs=28, scale=(1.07, 0.97, 1.0), cap_bottom=False, swatch="white_clean")
    b.add_torus(0.280, 0.020, major_segs=28, minor_segs=8, loc=(0, 0, -0.070), scale=(1.07, 0.97, 1.0), swatch="awning_red")
    b.add_sphere((0.27, 0.25, 0.165), loc=(0, 0, 0.175), u_segs=18, v_segs=12, swatch="white_clean")
    for i in range(7):
        ang = 2.0 * math.pi * i / 7.0 + 0.25
        b.add_sphere((0.162, 0.155, 0.135), loc=(math.cos(ang) * 0.195, math.sin(ang) * 0.178, 0.165 + (0.016 if i % 2 == 0 else -0.008)),
                     u_segs=14, v_segs=10, swatch="white_clean")
    return b.build_object(ground_to_zero=False)


def build_hat_04_mayor():
    """Cute plump mini gentleman Mayor Top Hat with golden ribbon & star badge!"""
    b = ChibiBuilder("A_Hat_Mayor")
    prof = [(0.19, -0.076), (0.26, -0.090), (0.37, -0.096), (0.40, -0.074), (0.36, -0.052),
            (0.24, -0.042), (0.25, 0.12), (0.28, 0.23), (0.25, 0.26), (0, 0.27)]
    b.add_lathe(prof, segs=30, scale=(1.06, 0.98, 1.0), cap_bottom=False, swatch="iron_dark")
    b.add_torus(0.252, 0.028, major_segs=26, minor_segs=8, loc=(0, 0, -0.018), scale=(1.06, 0.98, 1.0), swatch="awning_red")
    # Shiny golden Mayor front star-coin emblem
    b.add_cylinder(0.065, 0.065, 0.032, segs=16, loc=(0, -0.255, 0.035), rot_deg=(84, 0, 0), bevel_caps=0.01, swatch="gold_bell")
    return b.build_object(ground_to_zero=False)


def build_hat_05_citizen():
    """Cozy pastel knit beanie cap with ribbed cuff & fluffy pom-pom!"""
    b = ChibiBuilder("A_Hat_Citizen")
    prof = [(0.24, -0.105), (0.31, -0.118), (0.34, -0.092), (0.31, -0.045), (0.29, 0.028),
            (0.24, 0.115), (0.14, 0.178), (0, 0.195)]
    b.add_lathe(prof, segs=30, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="sky_pastel")
    # Ribbed cozy cream-white fold-up cuff
    b.add_torus(0.305, 0.046, major_segs=28, minor_segs=10, loc=(0, 0, -0.088), scale=(1.08, 0.98, 0.95), swatch="white_clean")
    # Fluffy pom-pom perched on top!
    b.add_sphere(0.092, loc=(0, 0.02, 0.245), u_segs=14, v_segs=10, swatch="white_clean")
    return b.build_object(ground_to_zero=False)


def build_hat_06_merchant():
    """Rich burgundy-velvet Merchant Fedora / Traveler Cap with golden band & playful plume feather!"""
    b = ChibiBuilder("A_Hat_Merchant")
    prof = [(0.21, -0.082), (0.28, -0.098), (0.42, -0.105), (0.44, -0.082), (0.38, -0.060),
            (0.27, -0.046), (0.25, 0.065), (0.20, 0.155), (0.10, 0.192), (0, 0.198)]
    b.add_lathe(prof, segs=30, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="merchant_velvet")
    b.add_torus(0.268, 0.026, major_segs=26, minor_segs=8, loc=(0, 0, -0.022), scale=(1.08, 0.98, 1.0), swatch="gold_bell")
    # Playful golden-cream feather tucked on left side!
    b.add_plump_leaf((0.26, -0.04, 0.01), length=0.24, max_w=0.055, max_thick=0.022, tilt_deg=-62, yaw_deg=15, arch_h=0.05, swatch="wheat_gold")
    return b.build_object(ground_to_zero=False)


def build_hat_07_shopper():
    """Adorable pastel sakura beret tilted jauntily with cute ribbon bow!"""
    b = ChibiBuilder("A_Hat_Shopper")
    prof = [(0.22, -0.086), (0.275, -0.095), (0.295, -0.065), (0.355, 0.015), (0.360, 0.082),
            (0.285, 0.145), (0.140, 0.175), (0, 0.182)]
    b.add_lathe(prof, segs=30, loc=(0.03, 0, -0.01), rot_deg=(4, 12, 0), scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="sakura_pink")
    # Cute little beret stem nub
    b.add_capsule((0.05, 0, 0.15), (0.07, 0.02, 0.21), 0.022, 0.018, segs=8, swatch="sakura_deep")
    # Cute candy-mint bow on right-front edge!
    bx, by, bz = 0.23, -0.20, -0.01
    b.add_sphere(0.030, loc=(bx, by, bz), u_segs=8, v_segs=6, swatch="candy_mint")
    b.add_sphere((0.068, 0.030, 0.042), loc=(bx + 0.045, by - 0.030, bz + 0.01), rot_deg=(0, 12, -35), u_segs=10, v_segs=8, swatch="candy_mint")
    b.add_sphere((0.068, 0.030, 0.042), loc=(bx - 0.035, by + 0.042, bz + 0.01), rot_deg=(0, -12, -35), u_segs=10, v_segs=8, swatch="candy_mint")
    return b.build_object(ground_to_zero=False)


def build_hat_08_gardener():
    """Floppy wide-brim Gardener Sunhat adorned with tiny daisy & lavender blooms!"""
    b = ChibiBuilder("A_Hat_Gardener")
    prof = [(0.20, -0.078), (0.27, -0.095), (0.42, -0.125), (0.52, -0.138), (0.54, -0.112),
            (0.49, -0.088), (0.31, -0.062), (0.26, 0.015), (0.21, 0.105), (0.11, 0.155), (0, 0.165)]
    b.add_lathe(prof, segs=32, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="butter_wall")
    b.add_torus(0.268, 0.026, major_segs=28, minor_segs=8, loc=(0, 0, -0.030), scale=(1.08, 0.98, 1.0), swatch="clover_green")
    # 3 cheerful tiny flowers tucked into the hatband!
    for ox, oy, sw in [(-0.14, -0.255, "tulip_coral"), (0.0, -0.275, "tulip_yellow"), (0.14, -0.255, "lavender_purple")]:
        b.add_sphere(0.048, loc=(ox, oy, -0.018), u_segs=10, v_segs=8, swatch=sw)
    return b.build_object(ground_to_zero=False)


def build_hat_09_miner():
    """Tough pastel-blue Miner Helmet with glowing golden headlamp on forehead!"""
    b = ChibiBuilder("A_Hat_Miner")
    prof = [(0.26, -0.115), (0.32, -0.126), (0.35, -0.108), (0.32, -0.082), (0.305, -0.015),
            (0.270, 0.072), (0.205, 0.145), (0.110, 0.190), (0, 0.205)]
    b.add_lathe(prof, segs=32, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="roof_slate")
    b.add_sphere((0.25, 0.18, 0.036), loc=(0, -0.275, -0.110), rot_deg=(14, 0, 0), u_segs=18, v_segs=10, swatch="roof_slate")
    # Headlamp strap & glowing golden beam housing!
    b.add_torus(0.306, 0.018, major_segs=28, minor_segs=6, loc=(0, 0, -0.042), scale=(1.08, 0.98, 1.0), swatch="iron_dark")
    b.add_cylinder(0.082, 0.072, 0.09, segs=16, loc=(0, -0.305, 0.015), rot_deg=(78, 0, 0), bevel_caps=0.015, swatch="iron_dark")
    b.add_cylinder(0.064, 0.064, 0.04, segs=14, loc=(0, -0.342, 0.022), rot_deg=(78, 0, 0), swatch="window_glow", mat_index=1)
    return b.build_object(ground_to_zero=False)


def build_hat_10_postman():
    """Cheerful blue-and-white Postman Peaked Cap with golden wing emblem!"""
    b = ChibiBuilder("A_Hat_Postman")
    prof = [(0.24, -0.102), (0.295, -0.114), (0.305, -0.068), (0.292, -0.008), (0.345, 0.075),
            (0.320, 0.135), (0.190, 0.158), (0, 0.165)]
    b.add_lathe(prof, segs=30, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="postman_blue")
    b.add_torus(0.298, 0.022, major_segs=28, minor_segs=6, loc=(0, 0, -0.062), scale=(1.08, 0.98, 1.0), swatch="white_clean")
    # Glossy dark visor bill pointing forward (-Y)
    b.add_sphere((0.26, 0.21, 0.035), loc=(0, -0.295, -0.105), rot_deg=(16, 0, 0), u_segs=18, v_segs=10, swatch="iron_dark")
    # Cute golden badge on cap front
    b.add_rounded_box((0.12, 0.036, 0.075), loc=(0, -0.312, 0.038), rot_deg=(-12, 0, 0), bevel=0.015, swatch="gold_bell")
    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# 2. 10 MATCHING PROFESSION PROPS (Socket_Hand_R or Socket_Back)
# ---------------------------------------------------------------------------
def build_prop_01_farmer_wheat():
    """Bundled golden wheat sheaf held cleanly outward in Hand_R (zero cheek clipping!)."""
    b = ChibiBuilder("A_Prop_Farmer_Wheat")
    for dx, dy, yaw in [(0, 0, 0), (-0.035, -0.02, 14), (0.035, 0.02, -14), (-0.015, 0.03, 8)]:
        b.add_capsule((-0.02 + dx * 0.4, -0.02 + dy * 0.4, -0.09),
                      (-0.10 + dx * 1.2, -0.10 + dy * 1.2, 0.20), 0.017, 0.013, segs=8, swatch="sprout_green")
        b.add_sphere((0.040, 0.040, 0.095), loc=(-0.12 + dx * 1.4, -0.12 + dy * 1.4, 0.25),
                     rot_deg=(16, -16 + yaw, 0), u_segs=8, v_segs=6, swatch="wheat_gold")
    b.add_torus(0.052, 0.017, major_segs=14, minor_segs=6, loc=(-0.04, -0.04, 0.01), rot_deg=(0, -14, 0), swatch="awning_red")
    return b.build_object(ground_to_zero=False)


def build_prop_02_lumber_axe():
    """Chunky rounded cartoon lumberjack axe tilted cleanly outward in Hand_R!"""
    b = ChibiBuilder("A_Prop_Lumber_Axe")
    b.add_capsule((-0.01, -0.01, -0.09), (-0.11, -0.14, 0.22), 0.023, 0.026, segs=10, swatch="wood_light")
    b.add_rounded_box((0.058, 0.17, 0.14), loc=(-0.12, -0.18, 0.19), rot_deg=(-20, -16, 0), bevel=0.022, swatch="metal_soft")
    return b.build_object(ground_to_zero=False)


def build_prop_03_chef_bread():
    """Plump toasty golden French baguette held cleanly outward in Hand_R!"""
    b = ChibiBuilder("A_Prop_Chef_Bread")
    b.add_capsule((-0.02, 0.02, -0.08), (-0.10, -0.16, 0.22), 0.056, 0.052, segs=12, swatch="bread_crust")
    for t in (0.30, 0.54, 0.78):
        b.add_rounded_box((0.086, 0.028, 0.032), loc=(-0.02 - 0.08 * t, 0.02 - 0.18 * t - 0.045, -0.08 + 0.30 * t),
                          rot_deg=(28, -12, 0), bevel=0.01, swatch="wheat_gold")
    return b.build_object(ground_to_zero=False)


def build_prop_04_mayor_bell():
    """Shiny golden Mayor Town-Rally Handbell (seamless handle-to-bell join) held in Hand_R!"""
    b = ChibiBuilder("A_Prop_Mayor_Bell")
    b.add_capsule((-0.02, -0.02, -0.06), (-0.06, -0.07, 0.08), 0.024, 0.022, segs=10, swatch="wood_dark")
    prof = [(0, 0.0), (0.040, 0.02), (0.075, 0.09), (0.115, 0.16), (0.105, 0.17), (0, 0.14)]
    b.add_lathe(prof, segs=16, loc=(-0.06, -0.07, 0.07), rot_deg=(-24, -14, 0), swatch="gold_bell")
    b.add_sphere(0.032, loc=(-0.09, -0.14, 0.22), u_segs=8, v_segs=6, swatch="gold_bell")
    return b.build_object(ground_to_zero=False)


def build_prop_05_citizen_mug():
    """Cozy pastel warm coffee/cocoa mug held in Hand_R!"""
    b = ChibiBuilder("A_Prop_Citizen_Mug")
    b.add_cylinder(0.072, 0.078, 0.15, segs=16, loc=(0, -0.04, 0.02), bevel_caps=0.018, swatch="wall_peach")
    b.add_cylinder(0.062, 0.062, 0.02, segs=14, loc=(0, -0.04, 0.088), swatch="sunflower_brown")
    b.add_torus(0.042, 0.014, major_segs=14, minor_segs=6, loc=(0.072, -0.04, 0.02), rot_deg=(90, 0, 0), swatch="wall_peach")
    return b.build_object(ground_to_zero=False)


def build_prop_06_merchant_pack():
    """Plump stuffed traveling Merchant Backpack seated cleanly at Socket_Back!"""
    b = ChibiBuilder("A_Prop_Merchant_Pack")
    # Main backpack body sits slightly behind Socket_Back (+Y = back!)
    b.add_rounded_box((0.28, 0.20, 0.30), loc=(0, 0.08, 0.06), bevel=0.06, swatch="leather_tan")
    b.add_rounded_box((0.26, 0.18, 0.08), loc=(0, 0.08, 0.20), bevel=0.03, swatch="merchant_velvet")
    # Rolled blanket bundle tied across top of pack
    b.add_cylinder(0.068, 0.068, 0.32, segs=14, loc=(0, 0.08, 0.27), rot_deg=(0, 90, 0), bevel_caps=0.02, swatch="straw_hat")
    # Golden buckle & coin pouch
    b.add_rounded_box((0.08, 0.05, 0.07), loc=(0, 0.185, 0.10), bevel=0.015, swatch="gold_bell")
    return b.build_object(ground_to_zero=False)


def build_prop_07_shopper_bag():
    """Cute pastel mint candy shopping tote bag dangling from Hand_R!"""
    b = ChibiBuilder("A_Prop_Shopper_Bag")
    # Bag hangs gently downward from hand grip (origin = handle top!)
    b.add_torus(0.062, 0.014, major_segs=16, minor_segs=6, loc=(0, -0.02, -0.02), rot_deg=(0, 90, 0), swatch="white_clean")
    b.add_rounded_box((0.12, 0.21, 0.22), loc=(-0.02, -0.02, -0.15), bevel=0.032, swatch="candy_mint", taper_top=0.90)
    # Cute pink ribbon accent & loaf peeking out of bag!
    b.add_rounded_box((0.13, 0.05, 0.06), loc=(-0.02, -0.02, -0.08), bevel=0.01, swatch="sakura_pink")
    b.add_sphere((0.045, 0.055, 0.055), loc=(-0.02, -0.05, -0.04), u_segs=8, v_segs=6, swatch="bread_crust")
    return b.build_object(ground_to_zero=False)


def build_prop_08_gardener_can():
    """Candy-pastel mini watering can held in Hand_R!"""
    b = ChibiBuilder("A_Prop_Gardener_Can")
    b.add_cylinder(0.088, 0.075, 0.16, segs=16, loc=(-0.02, -0.06, -0.04), bevel_caps=0.02, swatch="sky_pastel")
    b.add_torus(0.055, 0.015, major_segs=14, minor_segs=6, loc=(-0.02, 0.01, 0.01), rot_deg=(0, 90, 0), swatch="sky_pastel")
    # Long spout pointing forward (-Y) + golden rose sprinkler head!
    b.add_capsule((-0.02, -0.12, -0.07), (-0.02, -0.26, 0.04), 0.024, 0.016, segs=8, swatch="sky_pastel")
    b.add_cylinder(0.025, 0.046, 0.042, segs=12, loc=(-0.02, -0.28, 0.055), rot_deg=(-52, 0, 0), bevel_caps=0.008, swatch="gold_bell")
    return b.build_object(ground_to_zero=False)


def build_prop_09_miner_pickaxe():
    """Chunky cartoon mining pickaxe tilted cleanly outward in Hand_R!"""
    b = ChibiBuilder("A_Prop_Miner_Pickaxe")
    b.add_capsule((-0.01, -0.01, -0.09), (-0.10, -0.12, 0.22), 0.023, 0.025, segs=10, swatch="wood_mid")
    b.add_bezier_tube((-0.10, -0.27, 0.15), (-0.10, -0.12, 0.25), (-0.10, 0.04, 0.19), 0.018, 0.018, steps=8, segs=8, swatch="metal_soft")
    b.add_sphere(0.034, loc=(-0.10, -0.12, 0.22), u_segs=8, v_segs=6, swatch="iron_dark")
    return b.build_object(ground_to_zero=False)


def build_prop_10_postman_satchel():
    """Cozy leather Postman Mail Satchel with white envelopes peeking out at Socket_Back!"""
    b = ChibiBuilder("A_Prop_Postman_Satchel")
    b.add_rounded_box((0.26, 0.14, 0.22), loc=(0, 0.06, 0.02), bevel=0.045, swatch="leather_tan")
    b.add_rounded_box((0.24, 0.15, 0.09), loc=(0, 0.065, 0.08), bevel=0.025, swatch="postman_blue")
    # 2 crisp white envelopes peeking happily from top of bag!
    b.add_rounded_box((0.12, 0.03, 0.10), loc=(-0.04, 0.06, 0.16), rot_deg=(0, 12, 0), bevel=0.008, swatch="white_clean")
    b.add_rounded_box((0.11, 0.03, 0.09), loc=( 0.05, 0.06, 0.15), rot_deg=(0, -14, 0), bevel=0.008, swatch="sakura_pink")
    b.add_sphere(0.028, loc=(0, 0.14, 0.04), u_segs=8, v_segs=6, swatch="gold_bell")
    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# 3. 3 REPLACEABLE HEAD PLANTS (Origin at Socket_Sprout = (0, 0, 0.988))
# ---------------------------------------------------------------------------
def build_plant_sprout():
    b = ChibiBuilder("A_Plant_Sprout")
    b.add_capsule((0, 0, -0.005), (0.006, -0.003, 0.058), 0.018, 0.014, segs=12, swatch="sprout_green")
    b.add_plump_leaf((0.005, -0.002, 0.056), 0.178, 0.068, 0.029, -24, -14, 8, arch_h=0.048, swatch="sprout_green")
    b.add_plump_leaf((0.005, -0.002, 0.056), 0.152, 0.060, 0.026, -34, 166, -8, arch_h=0.044, swatch="sprout_green")
    return b.build_object(ground_to_zero=False)


def build_plant_clover():
    b = ChibiBuilder("A_Plant_Clover")
    b.add_capsule((0, 0, -0.005), (0.006, -0.016, 0.095), 0.018, 0.014, segs=12, swatch="clover_green")
    center = Vector((0.006, -0.018, 0.100))
    tilt_rad = math.radians(34.0)
    for i in range(4):
        ang = math.radians(45.0 + i * 90.0)
        lx, ly = math.cos(ang) * 0.072, math.sin(ang) * 0.072
        pos = center + Vector((lx, ly * math.cos(tilt_rad), ly * math.sin(tilt_rad)))
        b.add_sphere((0.076, 0.064, 0.026), loc=pos, rot_deg=(34 * math.sin(ang), -34 * math.cos(ang), math.degrees(ang)),
                     u_segs=12, v_segs=8, swatch="clover_green")
    b.add_sphere(0.024, loc=center + Vector((0, -0.004, 0.006)), u_segs=10, v_segs=8, swatch="sprout_green")
    return b.build_object(ground_to_zero=False)


def build_plant_daisy():
    b = ChibiBuilder("A_Plant_Daisy")
    b.add_capsule((0, 0, -0.005), (0, -0.020, 0.100), 0.018, 0.014, segs=12, swatch="sprout_green")
    b.add_plump_leaf((0, -0.008, 0.044), 0.095, 0.038, 0.015, -18, -15, arch_h=0.022, swatch="sprout_green")
    b.add_plump_leaf((0, -0.008, 0.044), 0.090, 0.036, 0.014, -22, 195, arch_h=0.020, swatch="sprout_green")
    fc = Vector((0, -0.028, 0.128))
    tr = math.radians(38.0)
    b.add_sphere((0.072, 0.072, 0.042), loc=fc, rot_deg=(38, 0, 0), u_segs=14, v_segs=10, swatch="gold_bell")
    for i in range(9):
        ang = 2.0 * math.pi * i / 9.0
        lx, ly = math.cos(ang) * 0.110, math.sin(ang) * 0.110
        pos = fc + Vector((lx, ly * math.cos(tr), ly * math.sin(tr)))
        b.add_sphere((0.068, 0.042, 0.024), loc=pos, rot_deg=(38 * math.sin(ang), -38 * math.cos(ang), math.degrees(ang)),
                     u_segs=10, v_segs=8, swatch="white_clean")
    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# MAIN: BUILD ALL 23 ACCESSORIES, EXPORT FBXs, & RENDER LIVE FITTING SHEETS!
# ---------------------------------------------------------------------------
def main():
    print(f"=== Stage 3: Building 10-Profession Outfit Pack + 3 Plants (23 FBXs, {VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=False)

    professions = [
        ("Farmer",   build_hat_01_farmer,   build_prop_01_farmer_wheat,     "hand_r"),
        ("Lumber",   build_hat_02_hardhat,  build_prop_02_lumber_axe,       "hand_r"),
        ("Chef",     build_hat_03_chef,     build_prop_03_chef_bread,       "hand_r"),
        ("Mayor",    build_hat_04_mayor,    build_prop_04_mayor_bell,       "hand_r"),
        ("Citizen",  build_hat_05_citizen,  build_prop_05_citizen_mug,      "hand_r"),
        ("Merchant", build_hat_06_merchant, build_prop_06_merchant_pack,    "back"),
        ("Shopper",  build_hat_07_shopper,  build_prop_07_shopper_bag,      "hand_r"),
        ("Gardener", build_hat_08_gardener, build_prop_08_gardener_can,     "hand_r"),
        ("Miner",    build_hat_09_miner,    build_prop_09_miner_pickaxe,    "hand_r"),
        ("Postman",  build_hat_10_postman,  build_prop_10_postman_satchel,  "back"),
    ]

    built_profs = []
    for role, hat_fn, prop_fn, sock in professions:
        hat_o = hat_fn()
        prop_o = prop_fn()
        export_unity_fbx(hat_o, "Accessories")
        export_unity_fbx(prop_o, "Accessories")
        built_profs.append((role, hat_o, prop_o, sock))

    plants = [build_plant_sprout(), build_plant_clover(), build_plant_daisy()]
    for po in plants:
        export_unity_fbx(po, "Accessories")

    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_Accessories.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_Accessories_{VERSION}.blend"))

    # Studio Fitting Sheets on REAL v1.4 Tuanzi!
    studio_objs, cam_obj = setup_studio(floor_radius=6.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")
    rig, tuanzi_objs = append_tuanzi_reference((0, 0, 0), 0.0)
    default_sprout = next((o for o in tuanzi_objs if "Sprout" in o.name), None)

    for _, h, p, _ in built_profs:
        h.hide_render = True
        p.hide_render = True
    for po in plants:
        po.hide_render = True

    if default_sprout is not None:
        default_sprout.hide_render = True

    # 1) 10 Professions Fitting Sheet (2 rows x 5 cols, 3/4 Hero view showing BOTH Hat & Hand/Back Prop!)
    cell = 380
    sheet = np.zeros((cell * 2, cell * 5, 4), dtype=np.float32)
    for idx, (role, hat_o, prop_o, sock) in enumerate(built_profs):
        r, c = idx // 5, idx % 5
        hat_o.hide_render = False
        prop_o.hide_render = False
        hat_o.location = SOCKET_HEAD
        prop_o.location = SOCKET_HAND_R if sock == "hand_r" else SOCKET_BACK
        bpy.context.view_layer.update()

        if sock == "back":
            # 3/4 side-rear angle so BOTH hat and backpack/satchel read unmistakably!
            aim_camera(cam_obj, (-2.38, -0.75, 1.02), (0.0, 0.06, 0.62), lens=54.0)
        else:
            # 3/4 front-right angle showcasing face, hat, and right-hand tool/bag!
            aim_camera(cam_obj, (-1.65, -2.35, 1.05), (-0.05, 0.0, 0.62), lens=54.0)
        sheet[r * cell:(r + 1) * cell, c * cell:(c + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
        hat_o.hide_render = True
        prop_o.hide_render = True

    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_Accessories_10Professions_Fit.png"))

    # 2) 3 Head Plants Fitting Sheet (1 row x 3 cols)
    sheet_p = np.zeros((cell, cell * 3, 4), dtype=np.float32)
    for idx, po in enumerate(plants):
        po.hide_render = False
        po.location = SOCKET_SPROUT
        bpy.context.view_layer.update()
        aim_camera(cam_obj, (1.45, -2.25, 1.05), (0.0, 0.0, 0.72), lens=56.0)
        sheet_p[:, idx * cell:(idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
        po.hide_render = True
    save_sheet_png(sheet_p, os.path.join(PREVIEW_DIR, "Preview_Accessories_Plants_Fit.png"))

    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] 23 Accessories (10 Professions + 3 Plants, {VERSION}) built & fitting-verified!")


if __name__ == "__main__":
    main()
