"""
Tạo ảnh nền chuyên nghiệp cho màn hình Login của hệ thống QĐ4750 Validator.

Chủ đề:  Bảo hiểm y tế / Khám chữa bệnh (BHYT/BHXH)
Tông màu: Đồng bộ theme webapp (gradient navy → medium blue)
Kích thước: 2560x1440 (retina-ready, cover 1080p+ monitors)
Output:   wwwroot/images/login_bg.png
"""
import math
import random
from PIL import Image, ImageDraw, ImageFilter

W, H = 2560, 1440
OUT  = r"D:\00.Work\09.Project\AI\BHXH\src\QD4750Validator.Web\wwwroot\images\login_bg.png"

# ── Theme palette ────────────────────────────────────────────────────────────
NAVY     = (13,  71, 161)   # #0D47A1
BLUE     = (21,  101, 192)  # #1565C0
MBLUE    = (25,  118, 210)  # #1976D2
LBLUE    = (66,  165, 245)  # #42A5F5
CYAN     = (0,   188, 212)  # accent
WHITE    = (255, 255, 255)
SOFT     = (227, 242, 253)  # very light blue

random.seed(42)  # reproducible layout

# ── 1. Diagonal gradient base ────────────────────────────────────────────────
def make_gradient():
    img = Image.new("RGB", (W, H), NAVY)
    px  = img.load()
    # Diagonal 135° gradient: navy → blue → medium blue
    for y in range(H):
        for x in range(W):
            t = (x + y) / (W + H)  # 0..1 diagonally
            if t < 0.55:
                r = t / 0.55
                c = tuple(int(NAVY[i]  + (BLUE[i]  - NAVY[i])  * r) for i in range(3))
            else:
                r = (t - 0.55) / 0.45
                c = tuple(int(BLUE[i]  + (MBLUE[i] - BLUE[i])  * r) for i in range(3))
            px[x, y] = c
    return img

# Faster gradient via Image.linear? Fallback to simple row-based since we mix colors
def make_gradient_fast():
    # Pillow linear gradient via numpy
    import numpy as np
    y, x = np.mgrid[0:H, 0:W]
    t = (x + y) / (W + H)
    t = np.clip(t, 0, 1)

    def blend(c1, c2, r): return tuple(int(c1[i] + (c2[i]-c1[i])*r) for i in range(3))

    # Build 3-stop gradient
    R = np.where(t < 0.55,
                 NAVY[0] + (BLUE[0]  - NAVY[0])  * (t/0.55),
                 BLUE[0] + (MBLUE[0] - BLUE[0])  * ((t-0.55)/0.45)).astype('uint8')
    G = np.where(t < 0.55,
                 NAVY[1] + (BLUE[1]  - NAVY[1])  * (t/0.55),
                 BLUE[1] + (MBLUE[1] - BLUE[1])  * ((t-0.55)/0.45)).astype('uint8')
    B = np.where(t < 0.55,
                 NAVY[2] + (BLUE[2]  - NAVY[2])  * (t/0.55),
                 BLUE[2] + (MBLUE[2] - BLUE[2])  * ((t-0.55)/0.45)).astype('uint8')

    arr = np.dstack([R, G, B])
    return Image.fromarray(arr, "RGB")

try:
    img = make_gradient_fast()
except Exception:
    img = make_gradient()

img = img.convert("RGBA")

# ── 2. Soft decorative blobs ─────────────────────────────────────────────────
def draw_soft_circle(base, cx, cy, r, color, alpha):
    layer = Image.new("RGBA", base.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.ellipse([cx-r, cy-r, cx+r, cy+r],
              fill=(color[0], color[1], color[2], alpha))
    layer = layer.filter(ImageFilter.GaussianBlur(r * 0.35))
    base.alpha_composite(layer)

draw_soft_circle(img,  150,  200, 600, LBLUE, 55)   # top-left
draw_soft_circle(img, 2200, 1250, 700, CYAN,  45)   # bottom-right
draw_soft_circle(img, 2400,  200, 500, MBLUE, 70)   # top-right
draw_soft_circle(img,  200, 1300, 450, BLUE,  60)   # bottom-left
draw_soft_circle(img, 1280,  720, 900, LBLUE, 25)   # center huge glow

# ── 3. Hexagonal honeycomb pattern (subtle medical grid) ─────────────────────
def draw_hexagons(base, size=80, opacity=18):
    layer = Image.new("RGBA", base.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    w = size * math.sqrt(3)
    h = size * 1.5
    for row in range(-2, int(H / h) + 4):
        for col in range(-2, int(W / w) + 4):
            cx = col * w + (w / 2 if row % 2 else 0)
            cy = row * h
            pts = [
                (cx + size * math.cos(math.radians(60*k + 30)),
                 cy + size * math.sin(math.radians(60*k + 30)))
                for k in range(6)
            ]
            d.polygon(pts, outline=(255, 255, 255, opacity), width=1)
    base.alpha_composite(layer)

draw_hexagons(img, size=70, opacity=14)

# ── 4. ECG heartbeat line — full width horizontal band ──────────────────────
def draw_ecg_line(base, y_center, amplitude=40, color=(255,255,255,80), width=2):
    layer = Image.new("RGBA", base.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    pts = []
    x = 0
    step = 16
    # Repeated ECG pattern
    pattern = [
        (0, 0), (step, 0), (step*2, 0),         # baseline
        (step*2.3, -amplitude*0.15),            # P wave up
        (step*2.6, 0),
        (step*2.9, amplitude*0.2),              # Q dip
        (step*3.0, -amplitude*1.2),             # R spike up (large)
        (step*3.1, amplitude*0.8),              # S dip down
        (step*3.3, 0),
        (step*3.8, -amplitude*0.3),             # T wave
        (step*4.1, 0),
        (step*5.5, 0), (step*7, 0),             # baseline
    ]
    pattern_width = step * 7
    while x < W + pattern_width:
        for dx, dy in pattern:
            pts.append((x + dx, y_center + dy))
        x += pattern_width
    d.line(pts, fill=color, width=width, joint="curve")
    base.alpha_composite(layer)

draw_ecg_line(img, y_center=H - 180, amplitude=60, color=(255,255,255,55),  width=3)
draw_ecg_line(img, y_center=H - 180 + 3, amplitude=60, color=(66,165,245,80), width=2)

# ── 5. Scattered medical icons (crosses, shields, plus signs) ────────────────
def draw_medical_cross(layer, cx, cy, size, color, alpha, width=0):
    d = ImageDraw.Draw(layer)
    arm = size
    thk = size / 3
    # Horizontal bar
    d.rounded_rectangle([cx-arm, cy-thk, cx+arm, cy+thk],
                        radius=thk*0.35,
                        fill=(color[0], color[1], color[2], alpha))
    # Vertical bar
    d.rounded_rectangle([cx-thk, cy-arm, cx+thk, cy+arm],
                        radius=thk*0.35,
                        fill=(color[0], color[1], color[2], alpha))

def draw_shield(layer, cx, cy, size, color, alpha, with_cross=True):
    d = ImageDraw.Draw(layer)
    w, h = size, size * 1.2
    pts = [
        (cx - w,       cy - h * 0.65),
        (cx + w,       cy - h * 0.65),
        (cx + w,       cy),
        (cx + w * 0.7, cy + h * 0.4),
        (cx,           cy + h * 0.6),
        (cx - w * 0.7, cy + h * 0.4),
        (cx - w,       cy),
    ]
    d.polygon(pts, fill=(color[0], color[1], color[2], alpha))
    if with_cross:
        # Inner cross
        arm = size * 0.45
        thk = size * 0.12
        d.rectangle([cx-arm, cy-thk, cx+arm, cy+thk], fill=(255, 255, 255, min(255, alpha + 80)))
        d.rectangle([cx-thk, cy-arm, cx+thk, cy+arm], fill=(255, 255, 255, min(255, alpha + 80)))

def draw_heart(layer, cx, cy, size, color, alpha):
    d = ImageDraw.Draw(layer)
    r = size / 2
    # Two circles + triangle
    d.ellipse([cx - size + 5, cy - r, cx + 5,        cy + r], fill=(color[0], color[1], color[2], alpha))
    d.ellipse([cx - 5,        cy - r, cx + size - 5, cy + r], fill=(color[0], color[1], color[2], alpha))
    # Triangle bottom
    d.polygon([
        (cx - size + 3, cy + r * 0.3),
        (cx + size - 3, cy + r * 0.3),
        (cx,            cy + size * 1.1)
    ], fill=(color[0], color[1], color[2], alpha))

icons_layer = Image.new("RGBA", img.size, (0, 0, 0, 0))

# Scatter icons — avoid center area where login card sits
def in_center_card(x, y, pad=450):
    return (W/2 - pad < x < W/2 + pad) and (H/2 - pad*1.2 < y < H/2 + pad*1.2)

for _ in range(22):
    while True:
        x = random.randint(80, W - 80)
        y = random.randint(80, H - 80)
        if not in_center_card(x, y):
            break
    kind = random.choice(["cross", "cross", "plus", "heart", "shield", "hex"])
    size = random.randint(24, 70)
    alpha = random.randint(18, 42)
    if kind in ("cross", "plus"):
        draw_medical_cross(icons_layer, x, y, size, WHITE, alpha)
    elif kind == "heart":
        draw_heart(icons_layer, x, y, size, LBLUE, alpha + 20)
    elif kind == "shield":
        draw_shield(icons_layer, x, y, size * 0.9, WHITE, alpha + 15, with_cross=True)

img.alpha_composite(icons_layer)

# ── 6. Main hero artwork — large shield + cross behind card area (subtle) ────
hero = Image.new("RGBA", img.size, (0, 0, 0, 0))
hd   = ImageDraw.Draw(hero)

# Large shield outline in top-right quadrant (non-centred to avoid card)
hero_cx, hero_cy = int(W * 0.78), int(H * 0.42)
hero_size = 260
draw_shield(hero, hero_cx, hero_cy, hero_size, WHITE, 55, with_cross=False)
# Draw the big cross inside with higher alpha
draw_medical_cross(hero, hero_cx, hero_cy + 20, int(hero_size * 0.55), WHITE, 130)

# Orbit circles around hero
for r_ring, alpha_ring in [(hero_size*1.6, 40), (hero_size*2.1, 30), (hero_size*2.7, 22)]:
    hd.ellipse([hero_cx - r_ring, hero_cy - r_ring, hero_cx + r_ring, hero_cy + r_ring],
               outline=(255, 255, 255, alpha_ring), width=2)

# Left-side complementary motif: stethoscope-like spiral
left_cx, left_cy = int(W * 0.22), int(H * 0.62)
for r_ring, alpha_ring in [(200, 35), (280, 25), (360, 18)]:
    hd.ellipse([left_cx - r_ring, left_cy - r_ring, left_cx + r_ring, left_cy + r_ring],
               outline=(255, 255, 255, alpha_ring), width=2)
draw_heart(hero, left_cx, left_cy, 90, LBLUE, 140)

img.alpha_composite(hero)

# ── 7. Dim overlay so login card has enough contrast in the center ──────────
vignette = Image.new("RGBA", img.size, (0, 0, 0, 0))
vd       = ImageDraw.Draw(vignette)
# Radial darkening at center (where card sits) — actually BRIGHTEN slightly for card readability
# Soft dark vignette at edges
vd.rectangle([0, 0, W, H], fill=(0, 0, 0, 0))
# Darken top and bottom edges slightly
for i in range(80):
    a = int(50 * (1 - i / 80))
    vd.line([(0, i), (W, i)], fill=(0, 0, 0, a))
    vd.line([(0, H - 1 - i), (W, H - 1 - i)], fill=(0, 0, 0, a))

img.alpha_composite(vignette)

# ── 8. Light slow sparkles (small dots) for depth ────────────────────────────
sparkle = Image.new("RGBA", img.size, (0, 0, 0, 0))
sd = ImageDraw.Draw(sparkle)
for _ in range(150):
    x, y = random.randint(0, W), random.randint(0, H)
    if in_center_card(x, y, pad=380):
        continue
    r = random.choice([1, 1, 1, 2, 2, 3])
    a = random.randint(40, 140)
    sd.ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, a))
img.alpha_composite(sparkle)

# ── Save ─────────────────────────────────────────────────────────────────────
img.convert("RGB").save(OUT, "PNG", optimize=True)
print("OK ->", OUT)
