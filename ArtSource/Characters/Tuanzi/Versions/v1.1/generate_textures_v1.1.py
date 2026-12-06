"""
Generate crisp, authentic 长草颜团子 (Budding Pop / Tuanzi) textures — v1.1+
Matched closely to official 3D 长草颜团子 renders:
  - Bold warm dark-espresso kaomoji line art (high readability from game camera)
  - Iconic wide-spaced round/oval dot eyes, signature 'ω' / cute smiles, bright rosy oval blushes
  - Clean snowy-milk-white blind-box body base + vibrant plump spring-green sprout gradient

Run via:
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

# Authentic 长草颜团子 color palette (sRGB 0..1)
INK = np.array([0.16, 0.11, 0.10], dtype=np.float32)            # Warm rich dark brown-espresso ink
WHITE = np.array([1.0, 1.0, 1.0], dtype=np.float32)
BLUSH = np.array([1.0, 0.50, 0.60], dtype=np.float32)           # Bright rosy peach-pink blush
BLUSH_SHINE = np.array([1.0, 0.88, 0.90], dtype=np.float32)     # Soft highlight inside blush
MOUTH_PINK = np.array([0.98, 0.44, 0.50], dtype=np.float32)     # Cute coral-pink open mouth fill
TEAR_BLUE = np.array([0.42, 0.80, 1.0], dtype=np.float32)       # Translucent sky-blue tear/sweat
SPARKLE_GOLD = np.array([1.0, 0.80, 0.22], dtype=np.float32)


def save_rgba_png(arr_top_down: np.ndarray, filepath: str):
    h, w, c = arr_top_down.shape
    assert c == 4
    flipped = np.clip(np.flipud(arr_top_down), 0.0, 1.0).astype(np.float32)
    img = bpy.data.images.new(os.path.basename(filepath), width=w, height=h, alpha=True)
    img.colorspace_settings.name = 'sRGB'
    img.pixels.foreach_set(flipped.ravel())
    img.filepath_raw = filepath
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)
    print(f"[Texture] Saved {filepath} ({w}x{h})")


def blend_over(canvas: np.ndarray, color_rgb: np.ndarray, alpha_mask: np.ndarray):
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


def sdf_fill(dist, aa=0.0055):
    return 1.0 - smoothstep(-aa, aa, dist)


def sdf_stroke(dist, half_width, aa=0.0055):
    return 1.0 - smoothstep(half_width - aa, half_width + aa, np.abs(dist))


def sd_circle(X, Y, cx, cy, r):
    return np.hypot(X - cx, Y - cy) - r


def sd_ellipse(X, Y, cx, cy, rx, ry):
    dx = (X - cx) / rx
    dy = (Y - cy) / ry
    return (np.hypot(dx, dy) - 1.0) * min(rx, ry)


def sd_segment(X, Y, x0, y0, x1, y1):
    px, py = X - x0, Y - y0
    bx, by = x1 - x0, y1 - y0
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


def draw_soft_blush(canvas, X, Y, cx, cy, rx=0.145, ry=0.082, strength=0.78):
    d = np.hypot((X - cx) / rx, (Y - cy) / ry)
    alpha = np.clip(1.0 - d * d, 0.0, 1.0) ** 1.35 * strength
    blend_over(canvas, BLUSH, alpha)
    # Subtle soft kawaii blush highlight lines (signature 长草颜团子 3D figurine detail!)
    for off in (-0.028, 0.018):
        d_s = sd_segment(X, Y, cx + off - 0.016, cy + 0.018, cx + off + 0.012, cy - 0.018)
        blend_over(canvas, BLUSH_SHINE, sdf_fill(d_s - 0.0085, aa=0.005) * 0.55)


def draw_blush_pair(canvas, X, Y, y=0.105, dx=0.395, rx=0.145, ry=0.082, strength=0.78):
    draw_soft_blush(canvas, X, Y, -dx, y, rx, ry, strength)
    draw_soft_blush(canvas, X, Y, dx, y, rx, ry, strength)


def draw_w_mouth(canvas, X, Y, cx=0.0, cy=0.045, half_w=0.105, h=0.062, lw=0.020):
    """Iconic 长草颜团子 plump 'ω' cat/mochi mouth sitting snugly right between the eyes!"""
    pts_l = arc_points(cx - half_w * 0.5, cy - h * 0.20, half_w * 0.5, h, 178, 0, 28)
    pts_r = arc_points(cx + half_w * 0.5, cy - h * 0.20, half_w * 0.5, h, 180, 2, 28)
    d = np.minimum(sd_polyline(X, Y, pts_l), sd_polyline(X, Y, pts_r))
    blend_over(canvas, INK, sdf_fill(d - lw))


def draw_sparkle(canvas, X, Y, cx, cy, r=0.042, color=SPARKLE_GOLD):
    dx = np.abs(X - cx)
    dy = np.abs(Y - cy)
    d = (dx ** 0.65 + dy ** 0.65) ** (1.0 / 0.65) - r
    blend_over(canvas, color, sdf_fill(d, aa=0.006))


def draw_teardrop(canvas, X, Y, cx, cy, r=0.052, h_top=0.105, color=TEAR_BLUE, alpha_mul=0.92):
    d_circ = sd_circle(X, Y, cx, cy, r)
    dy = Y - cy
    t = np.clip(-dy / h_top, 0.0, 1.0)
    half_w = r * (1.0 - t) ** 1.15
    in_cone = (dy <= 0.0) & (dy >= -h_top)
    d_cone = np.where(in_cone, np.abs(X - cx) - half_w, 1.0)
    d = np.minimum(d_circ, d_cone)
    blend_over(canvas, color, sdf_fill(d, aa=0.006) * alpha_mul)
    d_hi = sd_circle(X, Y, cx - r * 0.28, cy + r * 0.10, r * 0.26)
    blend_over(canvas, WHITE, sdf_fill(d_hi, aa=0.005) * 0.88)


def render_cell(expr_idx: int, size=512) -> np.ndarray:
    """
    Render one expression cell in [-0.74, 0.74] coords (X right, Y down).
    Matched to authentic 长草颜团子 official 3D proportions:
      - Generous bold dark oval eyes spaced at ±0.265
      - Signature 'ω' mouth right between eyes (high-mouth kawaii ratio!)
      - Vibrant soft pink oval blush cheeks directly outside/under each eye
    """
    lin = np.linspace(-0.74, 0.74, size, dtype=np.float32)
    X, Y = np.meshgrid(lin, lin)
    canvas = np.zeros((size, size, 4), dtype=np.float32)

    EX = 0.265
    EY = -0.015

    if expr_idx == 0:
        # 0: 呆萌默认 (•ω•) — iconic 长草颜团子 signature expression!
        draw_blush_pair(canvas, X, Y, y=0.088, dx=0.405, rx=0.140, ry=0.078, strength=0.78)
        for sx in (-1.0, 1.0):
            d_eye = sd_ellipse(X, Y, sx * EX, EY, 0.068, 0.078)
            blend_over(canvas, INK, sdf_fill(d_eye))
            # Crisp kawaii highlight dot (upper-left) + tiny secondary glimmer
            d_hi = sd_circle(X, Y, sx * EX - 0.020, EY - 0.025, 0.020)
            blend_over(canvas, WHITE, sdf_fill(d_hi, aa=0.004))
            d_hi2 = sd_circle(X, Y, sx * EX + 0.020, EY + 0.026, 0.009)
            blend_over(canvas, WHITE, sdf_fill(d_hi2, aa=0.003) * 0.75)
        draw_w_mouth(canvas, X, Y, cx=0.0, cy=0.032, half_w=0.105, h=0.056, lw=0.019)

    elif expr_idx == 1:
        # 1: 开心弯眼 (^▽^) / (>ω<) cheerful happy smile!
        draw_blush_pair(canvas, X, Y, y=0.100, dx=0.415, rx=0.148, ry=0.082, strength=0.84)
        for sx in (-1.0, 1.0):
            pts = arc_points(sx * EX, EY + 0.035, 0.102, 0.078, 200, 340, 32)
            d_eye = sd_polyline(X, Y, pts)
            blend_over(canvas, INK, sdf_fill(d_eye - 0.023))
        # Open happy D/U mouth with cute pink interior
        mx, my = 0.0, 0.038
        d_circ = sd_ellipse(X, Y, mx, my, 0.102, 0.095)
        d_cut = (my - 0.010) - Y
        d_fill = np.maximum(d_circ, d_cut)
        blend_over(canvas, MOUTH_PINK, sdf_fill(d_fill))
        blend_over(canvas, INK, sdf_stroke(d_fill, 0.017))
        draw_sparkle(canvas, X, Y, 0.49, -0.18, r=0.044, color=SPARKLE_GOLD)
        draw_sparkle(canvas, X, Y, -0.50, -0.14, r=0.032, color=SPARKLE_GOLD)

    elif expr_idx == 2:
        # 2: 被抓惊恐 (⊙口⊙)
        draw_blush_pair(canvas, X, Y, y=0.125, dx=0.420, rx=0.135, ry=0.072, strength=0.75)
        for sx in (-1.0, 1.0):
            d_ring = sd_circle(X, Y, sx * EX, EY - 0.01, 0.108)
            blend_over(canvas, WHITE, sdf_fill(d_ring))
            blend_over(canvas, INK, sdf_stroke(d_ring, 0.020))
            d_pupil = sd_circle(X, Y, sx * EX, EY - 0.01, 0.030)
            blend_over(canvas, INK, sdf_fill(d_pupil))
        # Panicked open trembling 'O' mouth
        angles = np.linspace(0, 2 * math.pi, 80)
        pts = [(0.0 + 0.080 * (1.0 + 0.05 * math.sin(4 * a + 0.4)) * math.cos(a),
                0.135 + 0.100 * (1.0 + 0.05 * math.sin(4 * a + 0.4)) * math.sin(a)) for a in angles]
        d_m_fill = sd_ellipse(X, Y, 0.0, 0.135, 0.080, 0.098)
        blend_over(canvas, MOUTH_PINK, sdf_fill(d_m_fill))
        blend_over(canvas, INK, sdf_fill(sd_polyline(X, Y, pts) - 0.018))
        # Panic sweat drop on upper-right temple
        draw_teardrop(canvas, X, Y, 0.485, -0.20, r=0.052, h_top=0.110, color=TEAR_BLUE, alpha_mul=0.95)

    elif expr_idx == 3:
        # 3: 甩飞晕眩 (@_@)
        draw_blush_pair(canvas, X, Y, y=0.118, dx=0.420, rx=0.138, ry=0.074, strength=0.76)
        for sx in (-1.0, 1.0):
            ts = np.linspace(0.0, 4.6 * math.pi, 96)
            pts = []
            for t in ts:
                r = 0.008 + 0.108 * (t / (4.6 * math.pi))
                ang = t * sx
                pts.append((sx * EX + r * math.cos(ang), EY + r * math.sin(ang)))
            blend_over(canvas, INK, sdf_fill(sd_polyline(X, Y, pts) - 0.017))
        xs = np.linspace(-0.105, 0.105, 48)
        pts_m = [(x, 0.115 + 0.026 * math.sin(x * math.pi / 0.050)) for x in xs]
        blend_over(canvas, INK, sdf_fill(sd_polyline(X, Y, pts_m) - 0.018))

    elif expr_idx == 4:
        # 4: 委屈含泪 (T_T)
        draw_blush_pair(canvas, X, Y, y=0.112, dx=0.420, rx=0.138, ry=0.074, strength=0.75)
        for sx in (-1.0, 1.0):
            ex = sx * EX
            d_stream = sd_ellipse(X, Y, ex, EY + 0.155, 0.050, 0.150)
            blend_over(canvas, TEAR_BLUE, sdf_fill(d_stream, aa=0.014) * 0.70)
            d_pool = sd_ellipse(X, Y, ex, EY + 0.048, 0.080, 0.042)
            blend_over(canvas, TEAR_BLUE, sdf_fill(d_pool, aa=0.010) * 0.88)
            d_th = sd_circle(X, Y, ex - 0.026, EY + 0.048, 0.020)
            blend_over(canvas, WHITE, sdf_fill(d_th, aa=0.005) * 0.92)
            pts_e = arc_points(ex, EY - 0.025, 0.092, 0.058, 20, 160, 28)
            blend_over(canvas, INK, sdf_fill(sd_polyline(X, Y, pts_e) - 0.021))
            d_brow = sd_segment(X, Y, ex - sx * 0.068, EY - 0.118, ex + sx * 0.068, EY - 0.080)
            blend_over(canvas, INK, sdf_fill(d_brow - 0.017))
        pts_m = arc_points(0.0, 0.155, 0.078, 0.056, 205, 335, 28)
        blend_over(canvas, INK, sdf_fill(sd_polyline(X, Y, pts_m) - 0.019))

    elif expr_idx == 5:
        # 5: 认真干活 (•̀ω•́)
        draw_blush_pair(canvas, X, Y, y=0.095, dx=0.405, rx=0.135, ry=0.074, strength=0.76)
        for sx in (-1.0, 1.0):
            ex = sx * EX
            d_eye = sd_ellipse(X, Y, ex, EY + 0.012, 0.068, 0.076)
            blend_over(canvas, INK, sdf_fill(d_eye))
            d_hi = sd_circle(X, Y, ex - 0.020, EY - 0.012, 0.020)
            blend_over(canvas, WHITE, sdf_fill(d_hi, aa=0.004))
            d_brow = sd_segment(X, Y, ex - sx * 0.075, EY - 0.082, ex + sx * 0.075, EY - 0.125)
            blend_over(canvas, INK, sdf_fill(d_brow - 0.020))
        draw_w_mouth(canvas, X, Y, cx=0.0, cy=0.068, half_w=0.105, h=0.055, lw=0.019)

    elif expr_idx == 6:
        # 6: 摸鱼流口水 (－ω－)
        draw_blush_pair(canvas, X, Y, y=0.100, dx=0.410, rx=0.140, ry=0.076, strength=0.72)
        for sx in (-1.0, 1.0):
            ex = sx * EX
            pts_e = arc_points(ex, EY - 0.02, 0.100, 0.048, 18, 162, 26)
            blend_over(canvas, INK, sdf_fill(sd_polyline(X, Y, pts_e) - 0.021))
        draw_w_mouth(canvas, X, Y, cx=0.0, cy=0.065, half_w=0.100, h=0.048, lw=0.018)
        draw_teardrop(canvas, X, Y, 0.088, 0.195, r=0.038, h_top=0.095, color=TEAR_BLUE, alpha_mul=0.92)
        z_pts = [(0.42, -0.27), (0.52, -0.27), (0.42, -0.17), (0.52, -0.17)]
        blend_over(canvas, TEAR_BLUE * 0.72 + INK * 0.28, sdf_fill(sd_polyline(X, Y, z_pts) - 0.015))

    elif expr_idx == 7:
        # 7: 鼓腮傲娇 (•̆₃•̆)
        draw_blush_pair(canvas, X, Y, y=0.095, dx=0.415, rx=0.155, ry=0.088, strength=0.88)
        for sx in (-1.0, 1.0):
            ex = sx * EX
            d_eye = sd_ellipse(X, Y, ex + 0.012, EY + 0.008, 0.066, 0.062)
            blend_over(canvas, INK, sdf_fill(d_eye))
            d_hi = sd_circle(X, Y, ex - 0.006, EY - 0.012, 0.018)
            blend_over(canvas, WHITE, sdf_fill(d_hi, aa=0.004))
            d_brow = sd_segment(X, Y, ex - sx * 0.068, EY - 0.078, ex + sx * 0.068, EY - 0.112)
            blend_over(canvas, INK, sdf_fill(d_brow - 0.018))
            if sx < 0:
                pts_c = arc_points(-0.215, 0.090, 0.062, 0.082, 128, 232, 24)
            else:
                pts_c = arc_points(0.215, 0.090, 0.062, 0.082, -52, 52, 24)
            blend_over(canvas, INK, sdf_fill(sd_polyline(X, Y, pts_c) - 0.015))
        pts_p1 = arc_points(-0.008, 0.056, 0.045, 0.032, -70, 90, 20)
        pts_p2 = arc_points(-0.008, 0.115, 0.048, 0.034, -90, 75, 20)
        d_m = np.minimum(sd_polyline(X, Y, pts_p1), sd_polyline(X, Y, pts_p2))
        blend_over(canvas, INK, sdf_fill(d_m - 0.017))

    return canvas


def generate_face_atlas():
    cell_size = 512
    cols, rows = 4, 2
    atlas = np.zeros((rows * cell_size, cols * cell_size, 4), dtype=np.float32)
    for idx in range(8):
        r, c = idx // cols, idx % cols
        atlas[r * cell_size:(r + 1) * cell_size, c * cell_size:(c + 1) * cell_size, :] = render_cell(idx, size=cell_size)
    save_rgba_png(atlas, os.path.join(TEX_OUT_DIR, "T_Tuanzi_FaceAtlas.png"))

    preview = atlas.copy()
    bg = np.array([0.995, 0.990, 0.985], dtype=np.float32)
    a = preview[..., 3:4]
    preview[..., :3] = preview[..., :3] * a + bg[None, None, :] * (1.0 - a)
    preview[..., 3] = 1.0
    for c in range(1, cols):
        preview[:, c * cell_size - 2:c * cell_size + 2, :3] = 0.86
    preview[cell_size - 2:cell_size + 2, :, :3] = 0.86
    save_rgba_png(preview, os.path.join(TEX_OUT_DIR, "_Preview_FaceAtlas_WhiteBG.png"))


def generate_body_albedo():
    """Clean, pure snowy-milk-white blind-box base with whisper-soft warm underside (100% tint-friendly)."""
    size = 1024
    v = np.linspace(0.0, 1.0, size, dtype=np.float32)[:, None]
    top_col = np.array([1.0, 0.998, 0.995], dtype=np.float32)
    bot_col = np.array([0.985, 0.972, 0.962], dtype=np.float32)
    grad = top_col[None, None, :] * (1.0 - v[..., None]) + bot_col[None, None, :] * v[..., None]
    rgb = np.broadcast_to(grad, (size, size, 3)).copy()
    arr = np.concatenate([rgb, np.ones((size, size, 1), dtype=np.float32)], axis=-1)
    save_rgba_png(arr, os.path.join(TEX_OUT_DIR, "T_Tuanzi_Body_Albedo.png"))


def generate_sprout_albedo():
    """Vibrant fresh lime-to-spring-green sprout gradient with glowing sunny tips & soft central vein."""
    size = 512
    u = np.linspace(0.0, 1.0, size, dtype=np.float32)[None, :]
    v_top_down = np.linspace(1.0, 0.0, size, dtype=np.float32)[:, None]

    base_col = np.array([0.28, 0.70, 0.20], dtype=np.float32)
    mid_col = np.array([0.46, 0.86, 0.25], dtype=np.float32)
    tip_col = np.array([0.74, 0.96, 0.34], dtype=np.float32)
    vein_col = np.array([0.84, 0.99, 0.50], dtype=np.float32)

    t1 = np.clip(v_top_down * 2.0, 0.0, 1.0)[..., None]
    t2 = np.clip((v_top_down - 0.5) * 2.0, 0.0, 1.0)[..., None]
    col = np.where(v_top_down[..., None] < 0.5,
                   base_col * (1.0 - t1) + mid_col * t1,
                   mid_col * (1.0 - t2) + tip_col * t2)

    vein_dist = np.abs(u - 0.5)
    vein_mask = np.exp(-(vein_dist / 0.05) ** 2) * np.clip((v_top_down - 0.25) / 0.35, 0.0, 1.0) * np.clip((0.92 - v_top_down) / 0.2, 0.0, 1.0)
    col = col * (1.0 - 0.35 * vein_mask[..., None]) + vein_col * (0.35 * vein_mask[..., None])

    arr = np.concatenate([col, np.ones((size, size, 1), dtype=np.float32)], axis=-1)
    save_rgba_png(arr, os.path.join(TEX_OUT_DIR, "T_Tuanzi_Sprout_Albedo.png"))


if __name__ == "__main__":
    generate_face_atlas()
    generate_body_albedo()
    generate_sprout_albedo()
    print("[Texture] All v1.1 textures generated.")
