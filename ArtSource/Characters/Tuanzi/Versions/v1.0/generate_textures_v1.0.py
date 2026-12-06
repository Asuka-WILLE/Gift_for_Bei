"""
Generate clean, anti-aliased textures for 长草颜团子 (Tuanzi):
1. T_Tuanzi_FaceAtlas.png  (2048x1024 RGBA, 4x2 grid of 8 kaomoji expressions)
2. T_Tuanzi_Body_Albedo.png (1024x1024 RGBA, soft warm matte-white blind-box tintable base)
3. T_Tuanzi_Sprout_Albedo.png (512x512 RGBA, fresh tender spring-green sprout gradient + leaf veins)

Run via Blender's bundled Python (which includes numpy):
  D:\blender\blender.exe --background --python generate_textures.py
"""
import os
import math
import numpy as np
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "..", "..", ".."))
TEX_OUT_DIR = os.path.join(PROJECT_ROOT, "ArtSource", "Characters", "Tuanzi", "Textures")
os.makedirs(TEX_OUT_DIR, exist_ok=True)

# Color palette (sRGB 0..1)
INK = np.array([0.145, 0.115, 0.105], dtype=np.float32)          # Crisp warm espresso ink
WHITE = np.array([1.0, 1.0, 1.0], dtype=np.float32)
BLUSH = np.array([1.0, 0.44, 0.56], dtype=np.float32)           # Vibrant cute rosy pink blush
MOUTH_PINK = np.array([0.96, 0.42, 0.48], dtype=np.float32)     # Cute inner mouth coral-pink
TEAR_BLUE = np.array([0.40, 0.76, 1.0], dtype=np.float32)       # Translucent sky-blue tear/sweat
TEAR_HI = np.array([0.85, 0.96, 1.0], dtype=np.float32)
SPARKLE_GOLD = np.array([1.0, 0.78, 0.22], dtype=np.float32)


def save_rgba_png(arr_top_down: np.ndarray, filepath: str):
    """Save a (H, W, 4) float32 sRGB array (row 0 = top of image) to PNG via Blender."""
    h, w, c = arr_top_down.shape
    assert c == 4
    # Blender Image pixels are bottom-to-top
    flipped = np.flipud(arr_top_down).astype(np.float32)
    flipped = np.clip(flipped, 0.0, 1.0)
    img = bpy.data.images.new(os.path.basename(filepath), width=w, height=h, alpha=True)
    img.colorspace_settings.name = 'sRGB'
    img.pixels.foreach_set(flipped.ravel())
    img.filepath_raw = filepath
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)
    print(f"[Texture] Saved {filepath} ({w}x{h})")


def blend_over(canvas: np.ndarray, color_rgb: np.ndarray, alpha_mask: np.ndarray):
    """Standard Porter-Duff 'over' compositing in-place on canvas (H, W, 4)."""
    a_src = np.clip(alpha_mask, 0.0, 1.0)[..., None]
    a_dst = canvas[..., 3:4]
    out_a = a_src + a_dst * (1.0 - a_src)
    safe_out_a = np.where(out_a > 1e-6, out_a, 1.0)
    out_rgb = (color_rgb[None, None, :] * a_src + canvas[..., :3] * a_dst * (1.0 - a_src)) / safe_out_a
    canvas[..., :3] = np.where(out_a > 1e-6, out_rgb, 0.0)
    canvas[..., 3:4] = out_a


def smoothstep(edge0, edge1, x):
    t = np.clip((x - edge0) / (edge1 - edge0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def sdf_fill(dist, aa=0.0045):
    return 1.0 - smoothstep(-aa, aa, dist)


def sdf_stroke(dist, half_width, aa=0.0045):
    return 1.0 - smoothstep(half_width - aa, half_width + aa, np.abs(dist))


def sd_circle(X, Y, cx, cy, r):
    return np.hypot(X - cx, Y - cy) - r


def sd_ellipse(X, Y, cx, cy, rx, ry):
    dx = (X - cx) / rx
    dy = (Y - cy) / ry
    d = np.hypot(dx, dy)
    # Approximate Euclidean distance scaled by min radius
    return (d - 1.0) * min(rx, ry)


def sd_segment(X, Y, x0, y0, x1, y1):
    px = X - x0
    py = Y - y0
    bx = x1 - x0
    by = y1 - y0
    denom = bx * bx + by * by + 1e-12
    h = np.clip((px * bx + py * by) / denom, 0.0, 1.0)
    return np.hypot(px - bx * h, py - by * h)


def sd_polyline(X, Y, pts):
    d = np.full_like(X, 1e9)
    for i in range(len(pts) - 1):
        d = np.minimum(d, sd_segment(X, Y, pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1]))
    return d


def arc_points(cx, cy, rx, ry, a0_deg, a1_deg, steps=36):
    angles = np.linspace(math.radians(a0_deg), math.radians(a1_deg), steps)
    return [(cx + rx * math.cos(a), cy + ry * math.sin(a)) for a in angles]


def draw_soft_blush(canvas, X, Y, cx, cy, rx=0.115, ry=0.065, strength=0.78):
    d = np.hypot((X - cx) / rx, (Y - cy) / ry)
    alpha = np.clip(1.0 - d * d, 0.0, 1.0) ** 1.45 * strength
    blend_over(canvas, BLUSH, alpha)


def draw_blush_pair(canvas, X, Y, y=0.095, dx=0.295, rx=0.115, ry=0.064, strength=0.78):
    draw_soft_blush(canvas, X, Y, -dx, y, rx, ry, strength)
    draw_soft_blush(canvas, X, Y, dx, y, rx, ry, strength)


def draw_w_mouth(canvas, X, Y, cx=0.0, cy=0.065, half_w=0.068, h=0.042, lw=0.014):
    # Cute cat/tuanzi 'w' smile made of two smooth arcs
    pts_l = arc_points(cx - half_w * 0.5, cy - h * 0.25, half_w * 0.5, h, 175, 0, 24)
    pts_r = arc_points(cx + half_w * 0.5, cy - h * 0.25, half_w * 0.5, h, 180, 5, 24)
    d = np.minimum(sd_polyline(X, Y, pts_l), sd_polyline(X, Y, pts_r))
    blend_over(canvas, INK, sdf_fill(d - lw))


def draw_sparkle(canvas, X, Y, cx, cy, r=0.032, color=SPARKLE_GOLD):
    dx = np.abs(X - cx)
    dy = np.abs(Y - cy)
    # 4-point star
    d = (dx ** 0.65 + dy ** 0.65) ** (1.0 / 0.65) - r
    blend_over(canvas, color, sdf_fill(d, aa=0.005))


def draw_teardrop(canvas, X, Y, cx, cy, r=0.042, h_top=0.085, color=TEAR_BLUE, alpha_mul=0.9):
    # Teardrop: circle at (cx, cy) + triangle tip pointing UP to (cx, cy - h_top)
    # Note: in our cell coordinate system, Y increases DOWNWARD (-1 top, +1 bottom)
    d_circ = sd_circle(X, Y, cx, cy, r)
    # Smooth blend with tapered top
    dy = Y - cy
    t = np.clip(-dy / h_top, 0.0, 1.0)
    half_w = r * (1.0 - t) ** 1.15
    in_cone = (dy <= 0.0) & (dy >= -h_top)
    d_cone = np.where(in_cone, np.abs(X - cx) - half_w, 1.0)
    d = np.minimum(d_circ, d_cone)
    blend_over(canvas, color, sdf_fill(d, aa=0.005) * alpha_mul)
    # Tiny highlight inside tear
    d_hi = sd_circle(X, Y, cx - r * 0.28, cy + r * 0.12, r * 0.24)
    blend_over(canvas, WHITE, sdf_fill(d_hi, aa=0.004) * 0.85)


def render_cell(expr_idx: int, size=512) -> np.ndarray:
    """
    Render one expression cell in [-0.78, 0.78]x[-0.78, 0.78] coords (X right, Y down),
    maximizing texel density while preserving generous anti-bleed padding around each atlas tile.
    """
    lin = np.linspace(-0.68, 0.68, size, dtype=np.float32)
    X, Y = np.meshgrid(lin, lin)
    canvas = np.zeros((size, size, 4), dtype=np.float32)

    # Classic 长草颜团子 eye positions (wide & slightly low-mid)
    EX = 0.255
    EY = -0.025

    if expr_idx == 0:
        # 0: 呆萌默认 (•‿•)
        draw_blush_pair(canvas, X, Y, y=0.095, dx=0.315, rx=0.115, ry=0.060, strength=0.60)
        # Soft vertical-oval dot eyes
        for sx in (-1.0, 1.0):
            d_eye = sd_ellipse(X, Y, sx * EX, EY, 0.056, 0.068)
            blend_over(canvas, INK, sdf_fill(d_eye))
            # Cute tiny specular highlight dot in upper-left of each eye
            d_hi = sd_circle(X, Y, sx * EX - 0.017, EY - 0.022, 0.015)
            blend_over(canvas, WHITE, sdf_fill(d_hi, aa=0.003))
        # Tiny gentle curved smile right between/slightly under eyes
        pts = arc_points(0.0, 0.028, 0.056, 0.044, 22, 158, 28)
        d_m = sd_polyline(X, Y, pts)
        blend_over(canvas, INK, sdf_fill(d_m - 0.0145))

    elif expr_idx == 1:
        # 1: 开心弯眼 (^‿^)
        draw_blush_pair(canvas, X, Y, y=0.105, dx=0.325, rx=0.125, ry=0.064, strength=0.72)
        # Happy crescent upward eyes
        for sx in (-1.0, 1.0):
            pts = arc_points(sx * EX, EY + 0.032, 0.088, 0.070, 200, 340, 32)
            d_eye = sd_polyline(X, Y, pts)
            blend_over(canvas, INK, sdf_fill(d_eye - 0.019))
        # Cheerful open 'D' / smiling mouth
        # Upper edge flat-ish curve, lower edge deeper U
        mx, my = 0.0, 0.045
        d_circ = sd_ellipse(X, Y, mx, my, 0.082, 0.078)
        d_cut = (my - 0.005) - Y
        d_fill = np.maximum(d_circ, d_cut)
        blend_over(canvas, MOUTH_PINK, sdf_fill(d_fill))
        # Dark outline around open mouth
        blend_over(canvas, INK, sdf_stroke(d_fill, 0.012))
        # Cute little sparkle next to cheek
        draw_sparkle(canvas, X, Y, 0.44, -0.17, r=0.038, color=SPARKLE_GOLD)
        draw_sparkle(canvas, X, Y, -0.46, -0.13, r=0.026, color=SPARKLE_GOLD)

    elif expr_idx == 2:
        # 2: 被抓惊恐 (⊙口⊙)
        draw_blush_pair(canvas, X, Y, y=0.125, dx=0.33, rx=0.115, ry=0.055, strength=0.68)
        # Wide white shocked eyes with dark ring and tiny panicked dot pupils
        for sx in (-1.0, 1.0):
            d_ring = sd_circle(X, Y, sx * EX, EY - 0.01, 0.095)
            blend_over(canvas, WHITE, sdf_fill(d_ring))
            blend_over(canvas, INK, sdf_stroke(d_ring, 0.016))
            d_pupil = sd_circle(X, Y, sx * EX, EY - 0.01, 0.025)
            blend_over(canvas, INK, sdf_fill(d_pupil))
        # Trembling panicked open 'O' / bean mouth
        angles = np.linspace(0, 2 * math.pi, 80)
        pts = []
        for a in angles:
            wob = 1.0 + 0.055 * math.sin(4 * a + 0.5)
            pts.append((0.0 + 0.068 * wob * math.cos(a), 0.132 + 0.088 * wob * math.sin(a)))
        d_m_fill = sd_ellipse(X, Y, 0.0, 0.132, 0.068, 0.086)
        blend_over(canvas, MOUTH_PINK, sdf_fill(d_m_fill))
        d_m_line = sd_polyline(X, Y, pts)
        blend_over(canvas, INK, sdf_fill(d_m_line - 0.014))
        # Big panic sweat drop on upper-right temple
        draw_teardrop(canvas, X, Y, 0.445, -0.185, r=0.044, h_top=0.095, color=TEAR_BLUE, alpha_mul=0.95)
        # Thin dark outline on sweat drop for clarity
        d_sc = sd_circle(X, Y, 0.445, -0.185, 0.044)
        blend_over(canvas, INK, sdf_stroke(d_sc, 0.006) * 0.45)

    elif expr_idx == 3:
        # 3: 甩飞晕眩 (@_@)
        draw_blush_pair(canvas, X, Y, y=0.115, dx=0.33, rx=0.115, ry=0.056, strength=0.65)
        # Spiral eyes
        for sx in (-1.0, 1.0):
            ts = np.linspace(0.0, 4.7 * math.pi, 96)
            pts = []
            for t in ts:
                r = 0.006 + 0.095 * (t / (4.7 * math.pi))
                ang = t * sx
                pts.append((sx * EX + r * math.cos(ang), EY + r * math.sin(ang)))
            d_sp = sd_polyline(X, Y, pts)
            blend_over(canvas, INK, sdf_fill(d_sp - 0.0135))
        # Wavy dizzy '~' mouth
        xs = np.linspace(-0.085, 0.085, 48)
        pts_m = [(x, 0.125 + 0.022 * math.sin(x * math.pi / 0.042)) for x in xs]
        d_m = sd_polyline(X, Y, pts_m)
        blend_over(canvas, INK, sdf_fill(d_m - 0.014))

    elif expr_idx == 4:
        # 4: 委屈含泪 (T_T)
        draw_blush_pair(canvas, X, Y, y=0.115, dx=0.335, rx=0.115, ry=0.056, strength=0.65)
        # Soft translucent tear waterfalls streaming under eyes
        for sx in (-1.0, 1.0):
            ex = sx * EX
            # Tear stream bar
            d_stream = sd_ellipse(X, Y, ex, EY + 0.145, 0.042, 0.135)
            blend_over(canvas, TEAR_BLUE, sdf_fill(d_stream, aa=0.012) * 0.65)
            # Glossy pooled tear drop at bottom of eyes
            d_pool = sd_ellipse(X, Y, ex, EY + 0.045, 0.068, 0.036)
            blend_over(canvas, TEAR_BLUE, sdf_fill(d_pool, aa=0.008) * 0.85)
            # Highlight bubble in tear
            d_th = sd_circle(X, Y, ex - 0.022, EY + 0.045, 0.016)
            blend_over(canvas, WHITE, sdf_fill(d_th, aa=0.004) * 0.9)
            # Sad closed/squinting > < or sad curved eyes
            pts_e = arc_points(ex, EY - 0.025, 0.078, 0.052, 22, 158, 28)
            d_e = sd_polyline(X, Y, pts_e)
            blend_over(canvas, INK, sdf_fill(d_e - 0.017))
            # Droopy sad eyebrows
            d_brow = sd_segment(X, Y, ex - sx * 0.055, EY - 0.105, ex + sx * 0.055, EY - 0.072)
            blend_over(canvas, INK, sdf_fill(d_brow - 0.013))
        # Trembling upturned pouty mouth
        pts_m = arc_points(0.0, 0.155, 0.065, 0.048, 205, 335, 28)
        d_m = sd_polyline(X, Y, pts_m)
        blend_over(canvas, INK, sdf_fill(d_m - 0.0145))

    elif expr_idx == 5:
        # 5: 认真干活 (•̀ᴗ•́)
        draw_blush_pair(canvas, X, Y, y=0.095, dx=0.315, rx=0.112, ry=0.055, strength=0.62)
        for sx in (-1.0, 1.0):
            ex = sx * EX
            # Focused sparkling dot eyes
            d_eye = sd_ellipse(X, Y, ex, EY + 0.01, 0.058, 0.065)
            blend_over(canvas, INK, sdf_fill(d_eye))
            d_hi = sd_circle(X, Y, ex - 0.017, EY - 0.012, 0.016)
            blend_over(canvas, WHITE, sdf_fill(d_hi, aa=0.003))
            # Determined angled eyebrows (\ /)
            d_brow = sd_segment(X, Y, ex - sx * 0.062, EY - 0.072, ex + sx * 0.062, EY - 0.108)
            blend_over(canvas, INK, sdf_fill(d_brow - 0.0155))
        # Confident little 'w' smile
        draw_w_mouth(canvas, X, Y, cx=0.0, cy=0.088, half_w=0.074, h=0.042, lw=0.014)

    elif expr_idx == 6:
        # 6: 摸鱼流口水 (－ω－)
        draw_blush_pair(canvas, X, Y, y=0.105, dx=0.32, rx=0.118, ry=0.058, strength=0.58)
        # Peaceful droopy horizontal closed eyes
        for sx in (-1.0, 1.0):
            ex = sx * EX
            pts_e = arc_points(ex, EY - 0.02, 0.085, 0.042, 20, 160, 26)
            d_e = sd_polyline(X, Y, pts_e)
            blend_over(canvas, INK, sdf_fill(d_e - 0.017))
        # Cute relaxed 'w' mouth
        draw_w_mouth(canvas, X, Y, cx=0.0, cy=0.082, half_w=0.072, h=0.036, lw=0.0135)
        # Cute glossy blue drool drop hanging from right corner of mouth!
        draw_teardrop(canvas, X, Y, 0.068, 0.185, r=0.032, h_top=0.082, color=TEAR_BLUE, alpha_mul=0.90)
        # Tiny floating "z" sleepy mark in upper right
        z_pts = [(0.40, -0.25), (0.48, -0.25), (0.40, -0.17), (0.48, -0.17)]
        d_z = sd_polyline(X, Y, z_pts)
        blend_over(canvas, TEAR_BLUE * 0.75 + INK * 0.25, sdf_fill(d_z - 0.011))

    elif expr_idx == 7:
        # 7: 鼓腮傲娇 (•̆₃•̆)
        draw_blush_pair(canvas, X, Y, y=0.095, dx=0.32, rx=0.132, ry=0.072, strength=0.82)
        for sx in (-1.0, 1.0):
            ex = sx * EX
            # Slightly flattened/sideways pouting eyes
            d_eye = sd_ellipse(X, Y, ex + 0.012, EY + 0.008, 0.056, 0.052)
            blend_over(canvas, INK, sdf_fill(d_eye))
            d_hi = sd_circle(X, Y, ex - 0.005, EY - 0.010, 0.014)
            blend_over(canvas, WHITE, sdf_fill(d_hi, aa=0.003))
            # Slight grumpy eyebrows
            d_brow = sd_segment(X, Y, ex - sx * 0.055, EY - 0.068, ex + sx * 0.055, EY - 0.095)
            blend_over(canvas, INK, sdf_fill(d_brow - 0.0145))
            # Cute puffed-cheek parenthesis curve '(' and ')' framing the rosy cheeks
            if sx < 0:
                pts_c = arc_points(-0.185, 0.092, 0.055, 0.074, 130, 232, 24)
            else:
                pts_c = arc_points(0.185, 0.092, 0.055, 0.074, -52, 50, 24)
            d_c = sd_polyline(X, Y, pts_c)
            blend_over(canvas, INK, sdf_fill(d_c - 0.0115))
        # Cute '3' / tiny pursed pout mouth
        pts_p1 = arc_points(-0.008, 0.066, 0.036, 0.025, -70, 90, 20)
        pts_p2 = arc_points(-0.008, 0.112, 0.038, 0.026, -90, 75, 20)
        d_m = np.minimum(sd_polyline(X, Y, pts_p1), sd_polyline(X, Y, pts_p2))
        blend_over(canvas, INK, sdf_fill(d_m - 0.0135))

    return canvas


def generate_face_atlas():
    cell_size = 512
    cols, rows = 4, 2
    atlas = np.zeros((rows * cell_size, cols * cell_size, 4), dtype=np.float32)
    for idx in range(8):
        r = idx // cols
        c = idx % cols
        cell = render_cell(idx, size=cell_size)
        atlas[r * cell_size:(r + 1) * cell_size, c * cell_size:(c + 1) * cell_size, :] = cell
    out_path = os.path.join(TEX_OUT_DIR, "T_Tuanzi_FaceAtlas.png")
    save_rgba_png(atlas, out_path)

    # Also save a preview sheet with soft warm-white backdrop and grid labels so visual inspection is easy
    preview = atlas.copy()
    bg = np.array([0.985, 0.972, 0.955], dtype=np.float32)
    a = preview[..., 3:4]
    preview[..., :3] = preview[..., :3] * a + bg[None, None, :] * (1.0 - a)
    preview[..., 3] = 1.0
    # Subtle grid lines
    for c in range(1, cols):
        preview[:, c * cell_size - 2:c * cell_size + 2, :3] = 0.85
    preview[cell_size - 2:cell_size + 2, :, :3] = 0.85
    save_rgba_png(preview, os.path.join(TEX_OUT_DIR, "_Preview_FaceAtlas_WhiteBG.png"))


def generate_body_albedo():
    """Soft warm milky-white matte base with ultra-subtle bottom warmth (fully tint-friendly in Unity)."""
    size = 1024
    v = np.linspace(0.0, 1.0, size, dtype=np.float32)[:, None]  # 0 top, 1 bottom
    # Pure soft milk-white on top (#FFFDFB) to gentle warm cream (#F7F1EB) near bottom
    top_col = np.array([0.996, 0.992, 0.986], dtype=np.float32)
    bot_col = np.array([0.968, 0.946, 0.928], dtype=np.float32)
    grad = top_col[None, None, :] * (1.0 - v[..., None]) + bot_col[None, None, :] * v[..., None]
    rgb = np.broadcast_to(grad, (size, size, 3)).copy()
    alpha = np.ones((size, size, 1), dtype=np.float32)
    arr = np.concatenate([rgb, alpha], axis=-1)
    save_rgba_png(arr, os.path.join(TEX_OUT_DIR, "T_Tuanzi_Body_Albedo.png"))


def generate_sprout_albedo():
    """Fresh vibrant tender green sprout texture (V=0 base stem -> V=1 bright leaf tips, U=0.5 midrib vein)."""
    size = 512
    u = np.linspace(0.0, 1.0, size, dtype=np.float32)[None, :]
    v_top_down = np.linspace(1.0, 0.0, size, dtype=np.float32)[:, None]  # 1 at top (tip), 0 at bottom (base)

    base_col = np.array([0.24, 0.62, 0.19], dtype=np.float32)   # Rich tender stem green
    mid_col = np.array([0.36, 0.78, 0.24], dtype=np.float32)    # Fresh grass green
    tip_col = np.array([0.62, 0.91, 0.31], dtype=np.float32)    # Sunny yellow-green tip
    vein_col = np.array([0.74, 0.96, 0.44], dtype=np.float32)   # Delicate bright central vein

    t1 = np.clip(v_top_down * 2.0, 0.0, 1.0)[..., None]
    t2 = np.clip((v_top_down - 0.5) * 2.0, 0.0, 1.0)[..., None]
    col = np.where(v_top_down[..., None] < 0.5,
                   base_col * (1.0 - t1) + mid_col * t1,
                   mid_col * (1.0 - t2) + tip_col * t2)

    # Subtle central vein highlight along u=0.5 in upper half (leaf region)
    vein_dist = np.abs(u - 0.5)
    vein_mask = np.exp(-(vein_dist / 0.045) ** 2) * np.clip((v_top_down - 0.25) / 0.35, 0.0, 1.0) * np.clip((0.95 - v_top_down) / 0.2, 0.0, 1.0)
    col = col * (1.0 - 0.38 * vein_mask[..., None]) + vein_col * (0.38 * vein_mask[..., None])

    alpha = np.ones((size, size, 1), dtype=np.float32)
    arr = np.concatenate([col, alpha], axis=-1)
    save_rgba_png(arr, os.path.join(TEX_OUT_DIR, "T_Tuanzi_Sprout_Albedo.png"))


if __name__ == "__main__":
    generate_face_atlas()
    generate_body_albedo()
    generate_sprout_albedo()
    print("[Texture] All textures generated successfully.")
