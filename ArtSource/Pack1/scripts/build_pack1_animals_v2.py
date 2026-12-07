"""
Art_Pack1 v2.1 — 20 Chibi Animals (6 Birds + 6 Pets + 8 Farm & Biome Animals)
All share T_Pack1_Palette.png (64-swatch URP SoftToon GPU Instancing) and match
the 1.0m Tuanzi collectible healing diorama scale!
Exports to UnityExport/Pack1/Animals/*.fbx and renders two EEVEE multi-view QA sheets.
"""
import os
import sys
import math
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack1_common import (
    ChibiBuilder,
    PREVIEW_DIR,
    clear_scene,
    ensure_palette_texture,
    export_unity_fbx,
    append_tuanzi_reference,
    setup_studio,
    aim_camera,
    render_to_numpy,
    save_sheet_png,
)
import numpy as np


# ---------------------------------------------------------------------------
# Reusable Cute Chibi Feature Helpers (facing -Y in Blender)
# ---------------------------------------------------------------------------
def add_cute_eyes(b, cx, cy, cz, sep=0.075, r=0.026, cheek_r=0.022, cheek_swatch="sakura_pink"):
    """Adds glossy dark chibi eyes with crisp white catchlights + optional rosy cheeks."""
    for s in (-1, 1):
        ex = cx + s * sep
        b.add_sphere(r, loc=(ex, cy, cz), u_segs=12, v_segs=10, swatch="iron_dark")
        # Tiny bright highlight dot upper-outer corner
        b.add_sphere(r * 0.36, loc=(ex + s * r * 0.22, cy - r * 0.78, cz + r * 0.30),
                     u_segs=8, v_segs=6, swatch="white_clean")
        if cheek_r > 0:
            b.add_sphere((cheek_r * 1.25, cheek_r * 0.65, cheek_r * 0.85),
                         loc=(ex + s * r * 0.85, cy + r * 0.25, cz - r * 1.15),
                         u_segs=10, v_segs=8, swatch=cheek_swatch)


def add_bird_base(name, body_sw, belly_sw, wing_sw, head_sw, beak_sw,
                  scale=1.0, tail_len=0.14, tail_sw=None, crest_sw=None,
                  bib_sw=None, olive_sprig=False, parrot_beak=False):
    """Builds a plump collectible chibi songbird/dove/parrot facing -Y."""
    b = ChibiBuilder(name)
    S = scale
    tail_sw = tail_sw or wing_sw

    # Cute stubby feet & tiny toes grounded near z=0
    for s in (-1, 1):
        fx = s * 0.055 * S
        b.add_capsule((fx, 0.0, 0.015 * S), (fx, 0.0, 0.085 * S), 0.013 * S, 0.012 * S, segs=8, swatch=beak_sw)
        for ta in (-22, 0, 22):
            rad = math.radians(ta)
            b.add_capsule((fx, -0.005 * S, 0.014 * S),
                          (fx + math.sin(rad) * 0.045 * S, -math.cos(rad) * 0.050 * S, 0.012 * S),
                          0.010 * S, 0.008 * S, segs=6, swatch=beak_sw)

    # Plump egg/teardrop torso
    b.add_sphere((0.125 * S, 0.145 * S, 0.118 * S), loc=(0, 0.01 * S, 0.175 * S),
                 rot_deg=(12, 0, 0), u_segs=20, v_segs=14, swatch=body_sw)
    # Soft cream/colored belly patch
    b.add_sphere((0.105 * S, 0.110 * S, 0.100 * S), loc=(0, -0.042 * S, 0.160 * S),
                 rot_deg=(10, 0, 0), u_segs=16, v_segs=12, swatch=belly_sw)

    if bib_sw:
        b.add_sphere((0.068 * S, 0.055 * S, 0.052 * S), loc=(0, -0.102 * S, 0.215 * S),
                     u_segs=14, v_segs=10, swatch=bib_sw)

    # Big cute round head
    hz = 0.275 * S
    hy = -0.055 * S
    b.add_sphere((0.108 * S, 0.108 * S, 0.102 * S), loc=(0, hy, hz), u_segs=20, v_segs=14, swatch=head_sw)

    # Tucked rounded chibi wings
    for s in (-1, 1):
        b.add_sphere((0.042 * S, 0.110 * S, 0.072 * S),
                     loc=(s * 0.118 * S, 0.025 * S, 0.185 * S),
                     rot_deg=(18, s * 14, -s * 12), u_segs=14, v_segs=10, swatch=wing_sw)

    # Perky fanned tail feathers
    for a in (-16, 0, 16):
        rad = math.radians(a)
        b.add_sphere((0.032 * S, tail_len * 0.55 * S, 0.016 * S),
                     loc=(math.sin(rad) * 0.045 * S, 0.155 * S + tail_len * 0.30 * S, 0.185 * S),
                     rot_deg=(24, 0, a), u_segs=10, v_segs=8, swatch=tail_sw)

    # Optional cute head crest
    if crest_sw:
        b.add_capsule((0, hy + 0.01 * S, hz + 0.085 * S),
                      (0, hy + 0.055 * S, hz + 0.145 * S), 0.022 * S, 0.008 * S, segs=8, swatch=crest_sw)
        b.add_capsule((0, hy - 0.01 * S, hz + 0.088 * S),
                      (0, hy + 0.025 * S, hz + 0.135 * S), 0.018 * S, 0.007 * S, segs=8, swatch=crest_sw)

    # Cute beak
    if parrot_beak:
        b.add_sphere((0.030 * S, 0.042 * S, 0.036 * S), loc=(0, hy - 0.108 * S, hz - 0.012 * S),
                     rot_deg=(28, 0, 0), u_segs=12, v_segs=10, swatch=beak_sw)
        b.add_capsule((0, hy - 0.125 * S, hz - 0.016 * S),
                      (0, hy - 0.138 * S, hz - 0.052 * S), 0.020 * S, 0.007 * S, segs=8, swatch=beak_sw)
    else:
        b.add_cylinder(0.032 * S, 0.004 * S, 0.068 * S, segs=12,
                       loc=(0, hy - 0.122 * S, hz - 0.010 * S), rot_deg=(95, 0, 0),
                       bevel_caps=0.0, swatch=beak_sw)

    if olive_sprig:
        b.add_curved_tube([(0, hy - 0.135 * S, hz - 0.018 * S),
                           (0.055 * S, hy - 0.155 * S, hz - 0.028 * S),
                           (0.105 * S, hy - 0.148 * S, hz - 0.012 * S)],
                          0.008 * S, segs=6, swatch="sprout_green")
        b.add_sphere((0.026 * S, 0.014 * S, 0.010 * S), loc=(0.068 * S, hy - 0.165 * S, hz - 0.010 * S),
                     rot_deg=(0, 20, -25), u_segs=8, v_segs=6, swatch="clover_green")
        b.add_sphere((0.024 * S, 0.013 * S, 0.010 * S), loc=(0.098 * S, hy - 0.155 * S, hz - 0.028 * S),
                     rot_deg=(0, -15, 20), u_segs=8, v_segs=6, swatch="sprout_green")

    add_cute_eyes(b, 0.0, hy - 0.088 * S, hz + 0.016 * S, sep=0.058 * S, r=0.021 * S, cheek_r=0.016 * S)
    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# 1. SIX BIRDS (N_Bird_*)
# ---------------------------------------------------------------------------
def build_bird_01_sparrow():
    return add_bird_base("N_Bird_Sparrow", body_sw="wood_light", belly_sw="cream_wall",
                         wing_sw="wood_mid", head_sw="roof_caramel", beak_sw="wheat_gold",
                         scale=1.00, tail_len=0.14, tail_sw="wood_dark", bib_sw="wood_dark")


def build_bird_02_robin():
    return add_bird_base("N_Bird_Robin", body_sw="roof_slate", belly_sw="tulip_coral",
                         wing_sw="iron_dark", head_sw="roof_slate", beak_sw="hardhat_yellow",
                         scale=1.02, tail_len=0.15, tail_sw="iron_dark")


def build_bird_03_bluebird():
    return add_bird_base("N_Bird_Bluebird", body_sw="sky_pastel", belly_sw="white_clean",
                         wing_sw="postman_blue", head_sw="sky_pastel", beak_sw="wheat_gold",
                         scale=1.04, tail_len=0.16, tail_sw="postman_blue", crest_sw="sky_pastel")


def build_bird_04_white_dove():
    return add_bird_base("N_Bird_WhiteDove", body_sw="white_clean", belly_sw="plaza_cream",
                         wing_sw="white_clean", head_sw="white_clean", beak_sw="roof_peach",
                         scale=1.08, tail_len=0.17, tail_sw="white_clean", olive_sprig=True)


def build_bird_05_parrot():
    return add_bird_base("N_Bird_Parrot", body_sw="clover_green", belly_sw="sprout_green",
                         wing_sw="sky_pastel", head_sw="tulip_yellow", beak_sw="tulip_coral",
                         scale=1.12, tail_len=0.22, tail_sw="postman_blue",
                         crest_sw="tulip_coral", parrot_beak=True)


def build_bird_06_owl():
    """Chubby round baby owl with cream facial discs and cute ear tufts."""
    b = ChibiBuilder("N_Bird_Owl")
    # Stubby golden owl feet
    for s in (-1, 1):
        b.add_sphere((0.042, 0.052, 0.022), loc=(s * 0.072, -0.02, 0.020), u_segs=10, v_segs=8, swatch="wheat_gold")
    # Chubby barrel torso + head merged like a collectible wooden owl toy
    b.add_sphere((0.165, 0.155, 0.185), loc=(0, 0, 0.195), u_segs=22, v_segs=16, swatch="wood_mid")
    b.add_sphere((0.125, 0.105, 0.135), loc=(0, -0.068, 0.170), u_segs=16, v_segs=12, swatch="cream_wall")
    # Cute scalloped feather spots on belly
    for r_idx, zf in enumerate((0.13, 0.18, 0.23)):
        xs = (-0.045, 0.0, 0.045) if r_idx % 2 == 0 else (-0.028, 0.028)
        for xf in xs:
            b.add_sphere((0.022, 0.015, 0.014), loc=(xf, -0.158 + abs(xf) * 0.35, zf), u_segs=8, v_segs=6, swatch="wood_light")
    # Round head
    b.add_sphere((0.150, 0.142, 0.128), loc=(0, -0.010, 0.355), u_segs=22, v_segs=14, swatch="wood_mid")
    # Big cream facial discs + giant round eyes!
    for s in (-1, 1):
        b.add_sphere((0.068, 0.036, 0.066), loc=(s * 0.062, -0.125, 0.362), u_segs=14, v_segs=10, swatch="cream_wall")
        b.add_sphere(0.034, loc=(s * 0.062, -0.150, 0.365), u_segs=12, v_segs=10, swatch="iron_dark")
        b.add_sphere(0.012, loc=(s * 0.062 + s * 0.008, -0.178, 0.376), u_segs=8, v_segs=6, swatch="white_clean")
        # Cute ear tufts
        b.add_capsule((s * 0.105, -0.02, 0.435), (s * 0.145, 0.00, 0.505), 0.032, 0.010, segs=8, swatch="wood_dark")
        # Folded wings
        b.add_sphere((0.044, 0.112, 0.118), loc=(s * 0.145, 0.015, 0.210), rot_deg=(8, s * 10, 0),
                     u_segs=14, v_segs=10, swatch="wood_dark")
    # Cute little triangular beak
    b.add_cylinder(0.026, 0.005, 0.048, segs=10, loc=(0, -0.165, 0.325), rot_deg=(108, 0, 0), bevel_caps=0.0, swatch="hardhat_yellow")
    # Stubby tail
    b.add_sphere((0.065, 0.065, 0.028), loc=(0, 0.155, 0.105), rot_deg=(28, 0, 0), u_segs=10, v_segs=8, swatch="wood_dark")
    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# 2. SIX COMMON PETS (N_Pet_*)
# ---------------------------------------------------------------------------
def build_pet_01_corgi():
    """Fluffy short-legged loaf Corgi with giant ears, red collar & heart butt!"""
    b = ChibiBuilder("N_Pet_Corgi")
    # 4 short stubby white paws
    for sx in (-1, 1):
        for sy in (-0.17, 0.16):
            b.add_capsule((sx * 0.115, sy, 0.035), (sx * 0.115, sy, 0.145), 0.048, 0.042, segs=10, swatch="white_clean")
    # Loaf body (toasted caramel back + cream fluffy belly/chest)
    b.add_sphere((0.185, 0.295, 0.155), loc=(0, 0.01, 0.235), u_segs=22, v_segs=14, swatch="bread_crust")
    b.add_sphere((0.158, 0.240, 0.125), loc=(0, -0.02, 0.185), u_segs=18, v_segs=12, swatch="white_clean")
    # Fluffy white heart-shaped corgi rump!
    for s in (-1, 1):
        b.add_sphere((0.095, 0.092, 0.105), loc=(s * 0.068, 0.265, 0.235), u_segs=14, v_segs=10, swatch="white_clean")
    b.add_sphere(0.050, loc=(0, 0.315, 0.285), u_segs=12, v_segs=10, swatch="white_clean")
    # Red collar + gold charm
    b.add_torus(0.118, 0.024, major_segs=20, minor_segs=8, loc=(0, -0.185, 0.305), rot_deg=(48, 0, 0), swatch="awning_red")
    b.add_sphere(0.028, loc=(0, -0.285, 0.228), u_segs=10, v_segs=8, swatch="gold_bell")
    # Big happy corgi head
    hy, hz = -0.225, 0.395
    b.add_sphere((0.158, 0.155, 0.145), loc=(0, hy, hz), u_segs=22, v_segs=14, swatch="bread_crust")
    # Cream cheeks & snout + forehead blaze
    b.add_sphere((0.135, 0.115, 0.092), loc=(0, hy - 0.055, hz - 0.042), u_segs=16, v_segs=12, swatch="white_clean")
    b.add_sphere((0.034, 0.045, 0.075), loc=(0, hy - 0.125, hz + 0.035), u_segs=10, v_segs=8, swatch="white_clean")
    b.add_sphere((0.068, 0.075, 0.052), loc=(0, hy - 0.145, hz - 0.038), u_segs=14, v_segs=10, swatch="white_clean")
    b.add_sphere((0.028, 0.024, 0.022), loc=(0, hy - 0.208, hz - 0.022), u_segs=10, v_segs=8, swatch="iron_dark")
    # Huge perky corgi ears with pink insides
    for s in (-1, 1):
        b.add_sphere((0.056, 0.035, 0.105), loc=(s * 0.122, hy + 0.015, hz + 0.142),
                     rot_deg=(12, s * 22, -s * 10), u_segs=14, v_segs=10, swatch="bread_crust")
        b.add_sphere((0.034, 0.020, 0.070), loc=(s * 0.120, hy - 0.008, hz + 0.138),
                     rot_deg=(12, s * 22, -s * 10), u_segs=10, v_segs=8, swatch="sakura_pink")
    add_cute_eyes(b, 0.0, hy - 0.132, hz + 0.018, sep=0.072, r=0.025, cheek_r=0.022)
    return b.build_object(ground_to_zero=True)


def build_pet_02_shiba():
    """Cheerful Shiba Inu with curled donut tail, signature cream brows & mint scarf!"""
    b = ChibiBuilder("N_Pet_Shiba")
    for sx in (-1, 1):
        for sy in (-0.16, 0.15):
            b.add_capsule((sx * 0.105, sy, 0.038), (sx * 0.105, sy, 0.185), 0.044, 0.038, segs=10, swatch="mushroom_amber")
            b.add_sphere((0.046, 0.052, 0.030), loc=(sx * 0.105, sy - 0.012, 0.028), u_segs=10, v_segs=8, swatch="cream_wall")
    b.add_sphere((0.170, 0.275, 0.155), loc=(0, 0.00, 0.275), u_segs=22, v_segs=14, swatch="mushroom_amber")
    b.add_sphere((0.145, 0.215, 0.115), loc=(0, -0.02, 0.215), u_segs=16, v_segs=12, swatch="cream_wall")
    # Curled donut tail on back
    b.add_torus(0.082, 0.042, major_segs=18, minor_segs=10, loc=(0, 0.235, 0.415), rot_deg=(0, 90, 0), swatch="mushroom_amber")
    b.add_sphere(0.045, loc=(0, 0.215, 0.478), u_segs=10, v_segs=8, swatch="cream_wall")
    # Mint bandana scarf
    b.add_torus(0.115, 0.026, major_segs=20, minor_segs=8, loc=(0, -0.175, 0.355), rot_deg=(42, 0, 0), swatch="candy_mint")
    b.add_sphere((0.075, 0.035, 0.072), loc=(0, -0.258, 0.275), rot_deg=(-20, 0, 0), u_segs=12, v_segs=8, swatch="candy_mint")
    # Big round Shiba head
    hy, hz = -0.210, 0.455
    b.add_sphere((0.155, 0.148, 0.142), loc=(0, hy, hz), u_segs=22, v_segs=14, swatch="mushroom_amber")
    b.add_sphere((0.142, 0.112, 0.088), loc=(0, hy - 0.048, hz - 0.042), u_segs=16, v_segs=12, swatch="cream_wall")
    b.add_sphere((0.068, 0.072, 0.052), loc=(0, hy - 0.140, hz - 0.038), u_segs=14, v_segs=10, swatch="cream_wall")
    b.add_sphere((0.026, 0.022, 0.020), loc=(0, hy - 0.200, hz - 0.020), u_segs=10, v_segs=8, swatch="iron_dark")
    # Cute Shiba white eyebrow dots!
    for s in (-1, 1):
        b.add_sphere((0.022, 0.016, 0.016), loc=(s * 0.055, hy - 0.132, hz + 0.064), u_segs=8, v_segs=6, swatch="cream_wall")
        b.add_cylinder(0.052, 0.008, 0.110, segs=12, loc=(s * 0.105, hy + 0.015, hz + 0.135),
                       rot_deg=(10, s * 20, 0), bevel_caps=0.0, swatch="mushroom_amber")
    add_cute_eyes(b, 0.0, hy - 0.128, hz + 0.015, sep=0.068, r=0.024, cheek_r=0.022)
    return b.build_object(ground_to_zero=True)


def build_pet_03_calico_cat():
    """Sitting fluffy Calico Kitten with asymmetric caramel/charcoal patches & gold bell."""
    b = ChibiBuilder("N_Pet_CalicoCat")
    # Sitting pear body
    b.add_sphere((0.155, 0.165, 0.175), loc=(0, 0.02, 0.165), u_segs=22, v_segs=14, swatch="white_clean")
    # Asymmetric calico spots on back & side
    b.add_sphere((0.090, 0.095, 0.088), loc=(0.085, 0.065, 0.185), u_segs=14, v_segs=10, swatch="bread_crust")
    b.add_sphere((0.075, 0.082, 0.078), loc=(-0.082, 0.085, 0.145), u_segs=14, v_segs=10, swatch="iron_dark")
    # Little front paws together
    for s in (-1, 1):
        b.add_capsule((s * 0.052, -0.108, 0.032), (s * 0.052, -0.095, 0.165), 0.036, 0.032, segs=10, swatch="white_clean")
    # Graceful curved upright tail
    b.add_curved_tube([(0, 0.155, 0.075), (0.04, 0.255, 0.165), (0.09, 0.275, 0.305), (0.04, 0.245, 0.375)],
                      [0.034, 0.032, 0.030, 0.026], segs=10, swatch="bread_crust")
    b.add_sphere(0.028, loc=(0.04, 0.245, 0.378), u_segs=10, v_segs=8, swatch="iron_dark")
    # Collar + golden bell
    b.add_torus(0.102, 0.020, major_segs=18, minor_segs=8, loc=(0, -0.025, 0.285), rot_deg=(12, 0, 0), swatch="awning_red")
    b.add_sphere(0.026, loc=(0, -0.132, 0.268), u_segs=10, v_segs=8, swatch="gold_bell")
    # Big round kitty head
    hy, hz = -0.035, 0.385
    b.add_sphere((0.152, 0.142, 0.132), loc=(0, hy, hz), u_segs=22, v_segs=14, swatch="white_clean")
    # Forehead calico patches
    b.add_sphere((0.078, 0.072, 0.068), loc=(-0.078, hy - 0.025, hz + 0.065), u_segs=12, v_segs=10, swatch="bread_crust")
    b.add_sphere((0.072, 0.068, 0.062), loc=(0.078, hy - 0.015, hz + 0.062), u_segs=12, v_segs=10, swatch="iron_dark")
    # Pointed cat ears (left caramel, right charcoal!)
    for s, esw in ((-1, "bread_crust"), (1, "iron_dark")):
        b.add_cylinder(0.052, 0.008, 0.105, segs=12, loc=(s * 0.098, hy, hz + 0.128),
                       rot_deg=(6, s * 18, 0), bevel_caps=0.0, swatch=esw)
        b.add_sphere((0.026, 0.014, 0.042), loc=(s * 0.095, hy - 0.022, hz + 0.118),
                     rot_deg=(6, s * 18, 0), u_segs=8, v_segs=6, swatch="sakura_pink")
    # Tiny pink nose
    b.add_sphere((0.020, 0.016, 0.015), loc=(0, hy - 0.142, hz - 0.014), u_segs=10, v_segs=8, swatch="sakura_deep")
    add_cute_eyes(b, 0.0, hy - 0.125, hz + 0.014, sep=0.065, r=0.024, cheek_r=0.022)
    return b.build_object(ground_to_zero=True)


def build_pet_04_orange_cat():
    """Extra-chubby bread-loaf Big Orange Tabby Cat sitting cozily!"""
    b = ChibiBuilder("N_Pet_OrangeCat")
    # Super round loaf body
    b.add_sphere((0.205, 0.255, 0.165), loc=(0, 0.02, 0.155), u_segs=22, v_segs=14, swatch="mushroom_amber")
    b.add_sphere((0.150, 0.120, 0.110), loc=(0, -0.145, 0.135), u_segs=16, v_segs=12, swatch="cream_wall")
    # Back tabby stripes (hugging back smoothly)
    for sy in (-0.06, 0.03, 0.12):
        b.add_sphere((0.155, 0.026, 0.032), loc=(0, sy, 0.278 - abs(sy) * 0.22), u_segs=14, v_segs=8, swatch="roof_caramel")
    # Tucked cream mittens
    for s in (-1, 1):
        b.add_sphere((0.055, 0.068, 0.036), loc=(s * 0.075, -0.215, 0.036), u_segs=12, v_segs=8, swatch="white_clean")
    # Fat curled tail resting along side
    b.add_curved_tube([(0, 0.245, 0.065), (0.145, 0.225, 0.065), (0.225, 0.105, 0.072), (0.225, -0.02, 0.078)],
                      [0.046, 0.046, 0.044, 0.040], segs=10, swatch="mushroom_amber")
    # Chubby round head
    hy, hz = -0.165, 0.335
    b.add_sphere((0.165, 0.150, 0.138), loc=(0, hy, hz), u_segs=22, v_segs=14, swatch="mushroom_amber")
    b.add_sphere((0.115, 0.088, 0.070), loc=(0, hy - 0.075, hz - 0.042), u_segs=14, v_segs=10, swatch="cream_wall")
    for s in (-1, 0, 1):
        b.add_sphere((0.015, 0.026, 0.040), loc=(s * 0.038, hy - 0.112, hz + 0.085), u_segs=8, v_segs=6, swatch="roof_caramel")
    for s in (-1, 1):
        b.add_cylinder(0.050, 0.010, 0.095, segs=12, loc=(s * 0.105, hy, hz + 0.125),
                       rot_deg=(8, s * 22, 0), bevel_caps=0.0, swatch="mushroom_amber")
        b.add_sphere((0.025, 0.014, 0.038), loc=(s * 0.102, hy - 0.022, hz + 0.116),
                     rot_deg=(8, s * 22, 0), u_segs=8, v_segs=6, swatch="sakura_pink")
    b.add_sphere((0.020, 0.016, 0.015), loc=(0, hy - 0.152, hz - 0.018), u_segs=10, v_segs=8, swatch="sakura_deep")
    add_cute_eyes(b, 0.0, hy - 0.132, hz + 0.014, sep=0.070, r=0.024, cheek_r=0.026)
    return b.build_object(ground_to_zero=True)


def build_pet_05_lop_bunny():
    """Soft snowy Lop-Eared Bunny holding a tiny bright carrot!"""
    b = ChibiBuilder("N_Pet_LopBunny")
    # Plump sitting bunny body
    b.add_sphere((0.155, 0.175, 0.165), loc=(0, 0.02, 0.165), u_segs=22, v_segs=14, swatch="white_clean")
    # Big fluffy cotton-ball tail
    b.add_sphere(0.072, loc=(0, 0.195, 0.125), u_segs=14, v_segs=10, swatch="white_clean")
    # Chubby back feet & front paws
    for s in (-1, 1):
        b.add_sphere((0.048, 0.095, 0.036), loc=(s * 0.092, -0.065, 0.034), u_segs=12, v_segs=8, swatch="white_clean")
        b.add_capsule((s * 0.062, -0.105, 0.155), (s * 0.045, -0.175, 0.175), 0.034, 0.028, segs=10, swatch="white_clean")
    # Cute miniature carrot held between front paws!
    b.add_cylinder(0.010, 0.038, 0.145, segs=12, loc=(0.015, -0.195, 0.165), rot_deg=(0, 26, 0), bevel_caps=0.0, swatch="maple_orange")
    for a in (-22, 0, 22):
        b.add_capsule((0.045, -0.195, 0.228), (0.045 + math.sin(math.radians(a)) * 0.045, -0.195, 0.285),
                      0.012, 0.008, segs=6, swatch="sprout_green")
    # Big soft round head
    hy, hz = -0.025, 0.365
    b.add_sphere((0.148, 0.145, 0.135), loc=(0, hy, hz), u_segs=22, v_segs=14, swatch="white_clean")
    # Long droopy lop ears hanging softly along cheeks
    for s in (-1, 1):
        b.add_capsule((s * 0.125, hy + 0.015, hz + 0.075), (s * 0.178, hy + 0.020, hz - 0.115),
                      0.046, 0.056, segs=12, swatch="white_clean")
        b.add_capsule((s * 0.122, hy - 0.006, hz + 0.058), (s * 0.168, hy - 0.002, hz - 0.095),
                      0.026, 0.032, segs=10, swatch="sakura_pink")
    # Tiny pink bunny nose
    b.add_sphere((0.020, 0.016, 0.015), loc=(0, hy - 0.145, hz - 0.012), u_segs=10, v_segs=8, swatch="sakura_deep")
    add_cute_eyes(b, 0.0, hy - 0.128, hz + 0.015, sep=0.064, r=0.023, cheek_r=0.024)
    return b.build_object(ground_to_zero=True)


def build_pet_06_hamster():
    """Extra-round golden puffball Hamster munching a plump sunflower seed!"""
    b = ChibiBuilder("N_Pet_Hamster")
    # Ultra-chubby pear-egg hamster body (butter cream & white belly)
    b.add_sphere((0.172, 0.165, 0.195), loc=(0, 0, 0.195), u_segs=24, v_segs=16, swatch="butter_wall")
    b.add_sphere((0.145, 0.115, 0.150), loc=(0, -0.072, 0.165), u_segs=18, v_segs=12, swatch="white_clean")
    # Golden back cap + stuffed cheeks!
    b.add_sphere((0.160, 0.145, 0.120), loc=(0, 0.028, 0.285), u_segs=18, v_segs=12, swatch="bread_crust")
    for s in (-1, 1):
        b.add_sphere((0.075, 0.072, 0.062), loc=(s * 0.108, -0.105, 0.242), u_segs=14, v_segs=10, swatch="white_clean")
        # Tiny pink paws & feet
        b.add_sphere((0.038, 0.052, 0.024), loc=(s * 0.078, -0.065, 0.022), u_segs=10, v_segs=8, swatch="sakura_pink")
        b.add_sphere((0.032, 0.042, 0.028), loc=(s * 0.055, -0.168, 0.162), u_segs=10, v_segs=8, swatch="sakura_pink")
        # Cute round teddy-bear ears
        b.add_sphere((0.045, 0.026, 0.045), loc=(s * 0.118, -0.015, 0.365), u_segs=12, v_segs=10, swatch="bread_crust")
        b.add_sphere((0.026, 0.015, 0.026), loc=(s * 0.116, -0.032, 0.362), u_segs=10, v_segs=8, swatch="sakura_pink")
    # Tiny stubby pom-pom tail
    b.add_sphere(0.034, loc=(0, 0.168, 0.088), u_segs=10, v_segs=8, swatch="white_clean")
    # Sunflower seed held in front paws!
    b.add_sphere((0.034, 0.026, 0.052), loc=(0, -0.195, 0.168), u_segs=12, v_segs=10, swatch="sunflower_brown")
    b.add_sphere((0.012, 0.028, 0.042), loc=(0, -0.197, 0.168), u_segs=8, v_segs=6, swatch="white_clean")
    b.add_sphere((0.022, 0.018, 0.016), loc=(0, -0.168, 0.268), u_segs=10, v_segs=8, swatch="sakura_deep")
    add_cute_eyes(b, 0.0, -0.145, 0.295, sep=0.068, r=0.024, cheek_r=0.025)
    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# 3. EIGHT FARM & BIOME ANIMALS (N_Farm_*, N_Wild_*)
# ---------------------------------------------------------------------------
def build_farm_01_hen():
    """Plump snowy-white Farm Hen with bright red comb, wattle & tail fan!"""
    b = ChibiBuilder("N_Farm_Hen")
    for s in (-1, 1):
        b.add_capsule((s * 0.075, 0, 0.018), (s * 0.075, 0, 0.125), 0.018, 0.016, segs=8, swatch="wheat_gold")
        for ta in (-25, 0, 25):
            r = math.radians(ta)
            b.add_capsule((s * 0.075, -0.005, 0.016),
                          (s * 0.075 + math.sin(r) * 0.065, -math.cos(r) * 0.070, 0.014), 0.014, 0.011, segs=6, swatch="wheat_gold")
    # Plump round hen body
    b.add_sphere((0.185, 0.235, 0.172), loc=(0, 0.02, 0.245), rot_deg=(8, 0, 0), u_segs=22, v_segs=14, swatch="white_clean")
    # Cozy folded wings
    for s in (-1, 1):
        b.add_sphere((0.055, 0.155, 0.095), loc=(s * 0.175, 0.025, 0.255), rot_deg=(12, s * 14, -s * 8),
                     u_segs=14, v_segs=10, swatch="plaza_cream")
    # Upturned tail feathers
    for a in (-20, 0, 20):
        b.add_sphere((0.042, 0.095, 0.065), loc=(math.sin(math.radians(a)) * 0.065, 0.235, 0.355),
                     rot_deg=(48, 0, a), u_segs=12, v_segs=8, swatch="white_clean")
    # Round head + neck
    hy, hz = -0.145, 0.395
    b.add_sphere((0.122, 0.125, 0.122), loc=(0, hy, hz), u_segs=20, v_segs=14, swatch="white_clean")
    # Scalloped bright red comb on top!
    for i, (yo, zo, rad) in enumerate(((-0.042, 0.125, 0.036), (0.005, 0.140, 0.042), (0.052, 0.120, 0.034))):
        b.add_sphere((0.024, rad, rad * 1.1), loc=(0, hy + yo, hz + zo), u_segs=10, v_segs=8, swatch="rose_red")
    # Cute golden beak + tiny red wattle
    b.add_cylinder(0.036, 0.005, 0.075, segs=12, loc=(0, hy - 0.145, hz - 0.008), rot_deg=(96, 0, 0), bevel_caps=0.0, swatch="hardhat_yellow")
    b.add_sphere((0.022, 0.020, 0.028), loc=(0, hy - 0.122, hz - 0.055), u_segs=10, v_segs=8, swatch="rose_red")
    add_cute_eyes(b, 0.0, hy - 0.098, hz + 0.020, sep=0.068, r=0.022, cheek_r=0.020)
    return b.build_object(ground_to_zero=True)


def build_farm_02_chick():
    """Super-round sunshine-yellow Fluffy Baby Chick!"""
    b = ChibiBuilder("N_Farm_Chick")
    for s in (-1, 1):
        b.add_capsule((s * 0.048, 0, 0.014), (s * 0.048, 0, 0.065), 0.012, 0.011, segs=8, swatch="maple_orange")
        b.add_sphere((0.030, 0.040, 0.014), loc=(s * 0.048, -0.018, 0.014), u_segs=8, v_segs=6, swatch="maple_orange")
    # Plump single yellow puffball body+head
    b.add_sphere((0.132, 0.138, 0.135), loc=(0, 0, 0.165), u_segs=20, v_segs=14, swatch="hardhat_yellow")
    # Tiny flap wing nubs + top feather curl
    for s in (-1, 1):
        b.add_sphere((0.032, 0.062, 0.044), loc=(s * 0.132, 0.010, 0.165), rot_deg=(12, s * 22, 0),
                     u_segs=10, v_segs=8, swatch="tulip_yellow")
    b.add_capsule((0, -0.01, 0.285), (0, 0.022, 0.338), 0.020, 0.008, segs=8, swatch="hardhat_yellow")
    b.add_capsule((0, 0.00, 0.288), (0.025, 0.015, 0.328), 0.015, 0.006, segs=8, swatch="tulip_yellow")
    # Tiny orange beak
    b.add_cylinder(0.026, 0.004, 0.052, segs=10, loc=(0, -0.148, 0.172), rot_deg=(94, 0, 0), bevel_caps=0.0, swatch="maple_orange")
    add_cute_eyes(b, 0.0, -0.118, 0.198, sep=0.058, r=0.021, cheek_r=0.020)
    return b.build_object(ground_to_zero=True)


def build_farm_03_duck():
    """Cheerful plump White Pond Duck with orange bill, webbed feet & blue ribbon!"""
    b = ChibiBuilder("N_Farm_Duck")
    for s in (-1, 1):
        b.add_capsule((s * 0.068, 0.0, 0.018), (s * 0.068, 0.0, 0.105), 0.018, 0.016, segs=8, swatch="maple_orange")
        b.add_sphere((0.052, 0.068, 0.018), loc=(s * 0.068, -0.025, 0.016), u_segs=10, v_segs=8, swatch="maple_orange")
    # Plump boat-shaped duck body
    b.add_sphere((0.175, 0.245, 0.148), loc=(0, 0.02, 0.215), rot_deg=(6, 0, 0), u_segs=22, v_segs=14, swatch="white_clean")
    for s in (-1, 1):
        b.add_sphere((0.048, 0.160, 0.088), loc=(s * 0.168, 0.035, 0.228), rot_deg=(10, s * 12, -s * 8),
                     u_segs=14, v_segs=10, swatch="plaza_cream")
    # Perky upturned duck tail
    b.add_cylinder(0.068, 0.014, 0.115, segs=12, loc=(0, 0.255, 0.285), rot_deg=(-45, 0, 0), bevel_caps=0.0, swatch="white_clean")
    # Sky-blue neck ribbon!
    b.add_torus(0.095, 0.022, major_segs=18, minor_segs=8, loc=(0, -0.135, 0.305), rot_deg=(24, 0, 0), swatch="sky_pastel")
    # Round head + iconic broad flat duck bill!
    hy, hz = -0.145, 0.405
    b.add_sphere((0.125, 0.128, 0.122), loc=(0, hy, hz), u_segs=20, v_segs=14, swatch="white_clean")
    b.add_sphere((0.062, 0.088, 0.034), loc=(0, hy - 0.145, hz - 0.018), u_segs=14, v_segs=10, swatch="maple_orange")
    add_cute_eyes(b, 0.0, hy - 0.104, hz + 0.022, sep=0.068, r=0.022, cheek_r=0.022)
    return b.build_object(ground_to_zero=True)


def build_farm_04_dairy_cow():
    """Chunky adorable Dairy Cow with black spots, pink snout & golden cowbell!"""
    b = ChibiBuilder("N_Farm_DairyCow")
    # 4 sturdy white legs + charcoal hooves
    for sx in (-1, 1):
        for sy in (-0.28, 0.26):
            b.add_capsule((sx * 0.185, sy, 0.075), (sx * 0.185, sy, 0.335), 0.068, 0.062, segs=12, swatch="white_clean")
            b.add_cylinder(0.072, 0.068, 0.095, segs=12, loc=(sx * 0.185, sy, 0.048), bevel_caps=0.015, swatch="iron_dark")
    # Chunky milky-white cow barrel
    b.add_sphere((0.325, 0.485, 0.285), loc=(0, 0.01, 0.485), u_segs=24, v_segs=16, swatch="white_clean")
    # Sculpted charcoal cow patches hugging the torso!
    b.add_sphere((0.185, 0.225, 0.165), loc=(0.175, -0.06, 0.565), u_segs=14, v_segs=10, swatch="iron_dark")
    b.add_sphere((0.165, 0.195, 0.155), loc=(-0.185, 0.16, 0.535), u_segs=14, v_segs=10, swatch="iron_dark")
    b.add_sphere((0.135, 0.155, 0.125), loc=(-0.155, -0.18, 0.455), u_segs=12, v_segs=10, swatch="iron_dark")
    # Cute pink udder underneath
    b.add_sphere((0.125, 0.135, 0.088), loc=(0, 0.135, 0.235), u_segs=12, v_segs=8, swatch="sakura_pink")
    # Swishing cow tail with charcoal tuft
    b.add_curved_tube([(0, 0.475, 0.525), (0.04, 0.555, 0.385), (0.08, 0.545, 0.255)],
                      [0.028, 0.022, 0.020], segs=8, swatch="white_clean")
    b.add_sphere((0.048, 0.048, 0.072), loc=(0.08, 0.545, 0.225), u_segs=10, v_segs=8, swatch="iron_dark")
    # Red leather collar + shiny golden cowbell!
    b.add_torus(0.215, 0.032, major_segs=24, minor_segs=8, loc=(0, -0.345, 0.565), rot_deg=(58, 0, 0), swatch="awning_red")
    b.add_cylinder(0.058, 0.038, 0.095, segs=14, loc=(0, -0.495, 0.395), bevel_caps=0.012, swatch="gold_bell")
    # Big blocky-round chibi cow head
    hy, hz = -0.445, 0.725
    b.add_sphere((0.235, 0.225, 0.215), loc=(0, hy, hz), u_segs=22, v_segs=14, swatch="white_clean")
    b.add_sphere((0.125, 0.115, 0.105), loc=(0.118, hy - 0.02, hz + 0.085), u_segs=14, v_segs=10, swatch="iron_dark")
    # Huge soft pink snout + nostrils!
    b.add_sphere((0.205, 0.145, 0.125), loc=(0, hy - 0.175, hz - 0.085), u_segs=18, v_segs=12, swatch="sakura_pink")
    for s in (-1, 1):
        b.add_sphere((0.026, 0.020, 0.022), loc=(s * 0.075, hy - 0.305, hz - 0.068), u_segs=8, v_segs=6, swatch="sakura_deep")
        # Curved little butter-cream horns
        b.add_curved_tube([(s * 0.125, hy + 0.02, hz + 0.165),
                           (s * 0.175, hy + 0.01, hz + 0.235),
                           (s * 0.155, hy - 0.01, hz + 0.285)],
                          [0.038, 0.028, 0.014], segs=8, swatch="butter_wall")
        # Floppy cow ears
        b.add_sphere((0.105, 0.045, 0.052), loc=(s * 0.255, hy + 0.02, hz + 0.085),
                     rot_deg=(0, s * 18, 0), u_segs=12, v_segs=8, swatch="white_clean")
        b.add_sphere((0.068, 0.028, 0.032), loc=(s * 0.255, hy - 0.008, hz + 0.080),
                     rot_deg=(0, s * 18, 0), u_segs=10, v_segs=6, swatch="sakura_pink")
    add_cute_eyes(b, 0.0, hy - 0.195, hz + 0.038, sep=0.105, r=0.032, cheek_r=0.026)
    return b.build_object(ground_to_zero=True)


def build_farm_05_fluffy_sheep():
    """Cloud-puff Fluffy Sheep with overlapping wool balls & cozy cream face!"""
    b = ChibiBuilder("N_Farm_FluffySheep")
    # 4 cute dark-cocoa legs
    for sx in (-1, 1):
        for sy in (-0.18, 0.17):
            b.add_capsule((sx * 0.135, sy, 0.045), (sx * 0.135, sy, 0.255), 0.048, 0.042, segs=10, swatch="wood_dark")
    # Fluffy cloud-ball wool cluster!
    wool_puffs = [
        ((0.00,  0.00, 0.39), 0.245),
        ((0.16, -0.10, 0.42), 0.175), ((-0.16, -0.10, 0.42), 0.175),
        ((0.17,  0.12, 0.41), 0.175), ((-0.17,  0.12, 0.41), 0.175),
        ((0.00, -0.19, 0.43), 0.180), (( 0.00,  0.22, 0.42), 0.185),
        ((0.00,  0.02, 0.54), 0.195), (( 0.12,  0.02, 0.50), 0.155), ((-0.12, 0.02, 0.50), 0.155),
        ((0.00,  0.34, 0.36), 0.095),  # Fluffy tail pom-pom
    ]
    for loc, rad in wool_puffs:
        b.add_sphere(rad, loc=loc, u_segs=14, v_segs=10, swatch="white_clean")
    # Cute cream head peeking out + wool crown tuft!
    hy, hz = -0.325, 0.505
    b.add_sphere((0.152, 0.158, 0.145), loc=(0, hy, hz), u_segs=20, v_segs=14, swatch="cream_wall")
    for ox, oz, r in ((0, 0.135, 0.088), (-0.062, 0.115, 0.068), (0.062, 0.115, 0.068)):
        b.add_sphere(r, loc=(ox, hy + 0.015, hz + oz), u_segs=12, v_segs=10, swatch="white_clean")
    # Droopy warm-brown ears
    for s in (-1, 1):
        b.add_sphere((0.088, 0.042, 0.048), loc=(s * 0.175, hy + 0.02, hz + 0.032),
                     rot_deg=(0, s * 28, 0), u_segs=12, v_segs=8, swatch="wood_light")
    b.add_sphere((0.024, 0.018, 0.016), loc=(0, hy - 0.155, hz - 0.022), u_segs=10, v_segs=8, swatch="sakura_deep")
    add_cute_eyes(b, 0.0, hy - 0.132, hz + 0.022, sep=0.068, r=0.024, cheek_r=0.024)
    return b.build_object(ground_to_zero=True)


def build_farm_06_pink_piglet():
    """Chubby rosy-pink Piglet with big button snout & curly corkscrew tail!"""
    b = ChibiBuilder("N_Farm_PinkPiglet")
    for sx in (-1, 1):
        for sy in (-0.17, 0.17):
            b.add_capsule((sx * 0.125, sy, 0.042), (sx * 0.125, sy, 0.195), 0.052, 0.046, segs=10, swatch="sakura_pink")
            b.add_cylinder(0.050, 0.048, 0.048, segs=10, loc=(sx * 0.125, sy, 0.024), bevel_caps=0.010, swatch="wood_dark")
    # Plump round piggy body
    b.add_sphere((0.235, 0.305, 0.215), loc=(0, 0.01, 0.295), u_segs=22, v_segs=14, swatch="sakura_pink")
    # Curly corkscrew piggy tail
    tail_pts = []
    for k in range(10):
        t = k / 9.0
        ang = t * math.pi * 2.5
        tail_pts.append((math.sin(ang) * 0.035, 0.305 + t * 0.085, 0.325 + math.cos(ang) * 0.035))
    b.add_curved_tube(tail_pts, 0.018, segs=8, swatch="sakura_deep")
    # Big round piggy head + oval snout
    hy, hz = -0.245, 0.405
    b.add_sphere((0.185, 0.175, 0.168), loc=(0, hy, hz), u_segs=22, v_segs=14, swatch="sakura_pink")
    b.add_cylinder(0.072, 0.068, 0.075, segs=16, loc=(0, hy - 0.175, hz - 0.032), rot_deg=(90, 0, 0),
                   bevel_caps=0.018, swatch="sakura_deep")
    for s in (-1, 1):
        b.add_sphere((0.018, 0.014, 0.022), loc=(s * 0.028, hy - 0.212, hz - 0.030), u_segs=8, v_segs=6, swatch="wood_dark")
        # Floppy forward-bent pig ears
        b.add_sphere((0.068, 0.055, 0.038), loc=(s * 0.132, hy - 0.018, hz + 0.138),
                     rot_deg=(28, s * 22, -s * 18), u_segs=12, v_segs=8, swatch="sakura_deep")
    add_cute_eyes(b, 0.0, hy - 0.155, hz + 0.032, sep=0.082, r=0.025, cheek_r=0.024, cheek_swatch="sakura_deep")
    return b.build_object(ground_to_zero=True)


def build_wild_07_squirrel():
    """Fluffy LumberCamp/Forest Squirrel with giant curled tail holding an acorn!"""
    b = ChibiBuilder("N_Wild_Squirrel")
    # Sitting pear torso
    b.add_sphere((0.125, 0.138, 0.155), loc=(0, 0, 0.155), u_segs=20, v_segs=14, swatch="roof_caramel")
    b.add_sphere((0.095, 0.095, 0.122), loc=(0, -0.052, 0.145), u_segs=14, v_segs=10, swatch="cream_wall")
    for s in (-1, 1):
        b.add_sphere((0.038, 0.078, 0.028), loc=(s * 0.072, -0.048, 0.026), u_segs=10, v_segs=8, swatch="roof_caramel")
        b.add_capsule((s * 0.055, -0.085, 0.175), (s * 0.042, -0.155, 0.185), 0.028, 0.024, segs=8, swatch="roof_caramel")
    # Giant fluffy S-curved squirrel tail!
    b.add_curved_tube([(0, 0.115, 0.085), (0, 0.245, 0.195), (0, 0.265, 0.385), (0, 0.185, 0.515), (0, 0.095, 0.545)],
                      [0.052, 0.085, 0.105, 0.112, 0.085], segs=14, swatch="bread_crust")
    # Chunky acorn held in paws!
    b.add_sphere((0.044, 0.044, 0.052), loc=(0, -0.175, 0.172), u_segs=12, v_segs=10, swatch="wood_light")
    b.add_sphere((0.050, 0.050, 0.032), loc=(0, -0.175, 0.212), u_segs=12, v_segs=8, swatch="wood_dark")
    b.add_capsule((0, -0.175, 0.238), (0.012, -0.175, 0.270), 0.010, 0.008, segs=6, swatch="wood_dark")
    # Big cute squirrel head + tufted ears
    hy, hz = -0.028, 0.345
    b.add_sphere((0.128, 0.128, 0.118), loc=(0, hy, hz), u_segs=20, v_segs=14, swatch="roof_caramel")
    b.add_sphere((0.088, 0.072, 0.058), loc=(0, hy - 0.068, hz - 0.034), u_segs=14, v_segs=10, swatch="cream_wall")
    for s in (-1, 1):
        b.add_sphere((0.036, 0.026, 0.062), loc=(s * 0.085, hy + 0.01, hz + 0.108),
                     rot_deg=(8, s * 16, 0), u_segs=10, v_segs=8, swatch="roof_caramel")
        b.add_sphere((0.022, 0.016, 0.038), loc=(s * 0.084, hy - 0.012, hz + 0.102),
                     rot_deg=(8, s * 16, 0), u_segs=8, v_segs=6, swatch="cream_wall")
    b.add_sphere((0.020, 0.016, 0.015), loc=(0, hy - 0.135, hz - 0.015), u_segs=10, v_segs=8, swatch="iron_dark")
    add_cute_eyes(b, 0.0, hy - 0.112, hz + 0.015, sep=0.058, r=0.022, cheek_r=0.020)
    return b.build_object(ground_to_zero=True)


def build_wild_08_baby_deer():
    """Gentle Sakura/Forest Spotted Fawn with cream back spots & tiny sprout charm!"""
    b = ChibiBuilder("N_Wild_BabyDeer")
    # 4 graceful chibi legs + dark hooves (tucked warmly into torso)
    for sx in (-1, 1):
        for sy in (-0.17, 0.17):
            b.add_capsule((sx * 0.100, sy, 0.055), (sx * 0.100, sy, 0.375), 0.038, 0.044, segs=10, swatch="wood_light")
            b.add_cylinder(0.042, 0.038, 0.065, segs=10, loc=(sx * 0.100, sy, 0.032), bevel_caps=0.010, swatch="wood_dark")
    # Slender-chibi fawn torso
    b.add_sphere((0.185, 0.325, 0.175), loc=(0, 0.01, 0.435), u_segs=22, v_segs=14, swatch="wood_light")
    b.add_sphere((0.145, 0.245, 0.118), loc=(0, -0.02, 0.355), u_segs=16, v_segs=12, swatch="cream_wall")
    # Cute white fawn polka-dot spots on back!
    for sx, sy, sz in ((-0.10, -0.06, 0.56), (0.10, -0.04, 0.56), (-0.12, 0.08, 0.54),
                       (0.12, 0.09, 0.54), (-0.07, 0.19, 0.53), (0.07, 0.19, 0.53), (0.0, 0.02, 0.59)):
        b.add_sphere((0.034, 0.038, 0.022), loc=(sx, sy, sz), u_segs=10, v_segs=8, swatch="white_clean")
    # Fluffy little upright fawn tail
    b.add_sphere((0.045, 0.068, 0.058), loc=(0, 0.335, 0.485), rot_deg=(28, 0, 0), u_segs=12, v_segs=8, swatch="white_clean")
    # Graceful neck & big doe-eyed head
    b.add_capsule((0, -0.215, 0.485), (0, -0.285, 0.685), 0.085, 0.068, segs=12, swatch="wood_light")
    b.add_sphere((0.068, 0.065, 0.125), loc=(0, -0.268, 0.535), u_segs=12, v_segs=10, swatch="cream_wall")
    hy, hz = -0.325, 0.755
    b.add_sphere((0.145, 0.165, 0.138), loc=(0, hy, hz), u_segs=22, v_segs=14, swatch="wood_light")
    b.add_sphere((0.078, 0.095, 0.068), loc=(0, hy - 0.135, hz - 0.042), u_segs=14, v_segs=10, swatch="cream_wall")
    b.add_sphere((0.028, 0.024, 0.022), loc=(0, hy - 0.215, hz - 0.028), u_segs=10, v_segs=8, swatch="wood_dark")
    # Large expressive leafy deer ears + tiny cute budding antlers!
    for s in (-1, 1):
        b.add_sphere((0.092, 0.036, 0.052), loc=(s * 0.165, hy + 0.035, hz + 0.088),
                     rot_deg=(12, -s * 24, 0), u_segs=12, v_segs=8, swatch="wood_light")
        b.add_sphere((0.060, 0.022, 0.032), loc=(s * 0.162, hy + 0.012, hz + 0.084),
                     rot_deg=(12, -s * 24, 0), u_segs=10, v_segs=6, swatch="sakura_pink")
        b.add_capsule((s * 0.052, hy + 0.02, hz + 0.122), (s * 0.078, hy + 0.02, hz + 0.215),
                      0.018, 0.012, segs=8, swatch="wood_dark")
        b.add_capsule((s * 0.068, hy + 0.02, hz + 0.172), (s * 0.105, hy - 0.01, hz + 0.205),
                      0.012, 0.008, segs=6, swatch="wood_dark")
    add_cute_eyes(b, 0.0, hy - 0.132, hz + 0.022, sep=0.072, r=0.026, cheek_r=0.022)
    return b.build_object(ground_to_zero=True)


def render_group_sheet(objs, title_file, cols, spacing_x, spacing_y, cam_pos, cam_target, lens=52.0):
    """Positions objects in neat rows + 1m Tuanzi scale reference and renders crisp EEVEE sheet."""
    rows = math.ceil(len(objs) / cols)
    for i, obj in enumerate(objs):
        c = i % cols
        r = i // cols
        x = (c - (cols - 1) * 0.5) * spacing_x
        y = ((rows - 1) * 0.5 - r) * spacing_y
        obj.location = (x, y, 0.0)
        obj.rotation_euler = (0.0, 0.0, math.radians(-18.0))

    # Place real 1.0m Tuanzi at top-right edge for 1:1 visual scale verification
    t_x = ((cols - 1) * 0.5 + 1.05) * spacing_x
    rig, t_objs = append_tuanzi_reference(location=(t_x, 0.0, 0.0), rot_z_deg=-22.0)

    studio_objs, cam = setup_studio(floor_radius=18.0, floor_color=(0.62, 0.86, 0.58, 1.0))
    aim_camera(cam, cam_pos, cam_target, lens=lens)

    tmp_png = os.path.join(PREVIEW_DIR, "_tmp_animals_render.png")
    img_arr = render_to_numpy(1440, 810, tmp_png)
    out_png = os.path.join(PREVIEW_DIR, title_file)
    save_sheet_png(img_arr, out_png)
    if os.path.exists(tmp_png):
        os.remove(tmp_png)

    for o in studio_objs + t_objs:
        if o and o.name in bpy.data.objects:
            bpy.data.objects.remove(o, do_unlink=True)


def main():
    ensure_palette_texture()

    # Sheet 1: 6 Birds + 6 Pets (12 assets)
    clear_scene()
    birds_and_pets = [
        build_bird_01_sparrow(),
        build_bird_02_robin(),
        build_bird_03_bluebird(),
        build_bird_04_white_dove(),
        build_bird_05_parrot(),
        build_bird_06_owl(),
        build_pet_01_corgi(),
        build_pet_02_shiba(),
        build_pet_03_calico_cat(),
        build_pet_04_orange_cat(),
        build_pet_05_lop_bunny(),
        build_pet_06_hamster(),
    ]
    for obj in birds_and_pets:
        export_unity_fbx(obj, "Animals")

    render_group_sheet(
        birds_and_pets,
        "Preview_Pack1_BirdsAndPets_12.png",
        cols=6, spacing_x=0.92, spacing_y=1.08,
        cam_pos=(0.45, -8.8, 4.1), cam_target=(0.45, 0.0, 0.22), lens=44.0
    )

    # Sheet 2: 8 Farm & Biome Animals
    clear_scene()
    farm_and_wild = [
        build_farm_01_hen(),
        build_farm_02_chick(),
        build_farm_03_duck(),
        build_farm_04_dairy_cow(),
        build_farm_05_fluffy_sheep(),
        build_farm_06_pink_piglet(),
        build_wild_07_squirrel(),
        build_wild_08_baby_deer(),
    ]
    for obj in farm_and_wild:
        export_unity_fbx(obj, "Animals")

    render_group_sheet(
        farm_and_wild,
        "Preview_Pack1_FarmAndWildAnimals_8.png",
        cols=4, spacing_x=1.35, spacing_y=1.45,
        cam_pos=(0.55, -9.2, 4.3), cam_target=(0.55, 0.0, 0.32), lens=44.0
    )

    print("[Pack1 Animals] Exported 20/20 animal FBXs (6 Birds + 6 Pets + 8 Farm/Biome Animals) successfully!")


if __name__ == "__main__":
    main()
