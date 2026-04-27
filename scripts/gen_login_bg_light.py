"""
Tạo ảnh nền chuyên nghiệp cho màn hình Login — chủ đề BHYT.

Tông màu:  Sáng, nhẹ, đồng bộ với trang Welcome (#F5F7FA → #BBDEFB)
Chủ đề:    Bảo Hiểm Y Tế — medical cross, stethoscope, ECG, thẻ BHYT,
            pills, hospital, heart
Kích thước: 2560x1440 (retina-ready)
Output:    wwwroot/images/login_bg.png  (ghi đè ảnh cũ)
"""
import math
import os
import random
from PIL import Image, ImageDraw, ImageFilter, ImageFont

W, H  = 2560, 1440
OUT   = r"D:\00.Work\09.Project\AI\BHXH\src\QD4750Validator.Web\wwwroot\images\login_bg.png"

# ── Palette — nhẹ, sáng như trang Welcome ───────────────────────────────
CBG       = (245, 247, 250)
SOFT_BLUE = (227, 242, 253)
LIGHT_BL  = (187, 222, 251)
MBLUE     = (100, 181, 246)
BLUE      = (25,  118, 210)
NAVY      = (13,  71,  161)
RED       = (229, 57,  53)       # medical red
PINK      = (244, 143, 177)      # soft pink for hearts
GREEN     = (102, 187, 106)
WHITE     = (255, 255, 255)

random.seed(7)

# ═══════════════════════════════════════════════════════════════════════
# 1. Base gradient — sáng với radial highlight lệch tâm
# ═══════════════════════════════════════════════════════════════════════
import numpy as np
y, x = np.mgrid[0:H, 0:W]
cx, cy = W * 0.4, H * 0.45
d = np.sqrt((x - cx) ** 2 + (y - cy) ** 2) / math.sqrt(W*W + H*H)
t = np.clip(d * 1.5, 0, 1)

R = (CBG[0] + (LIGHT_BL[0] - CBG[0]) * t).astype('uint8')
G = (CBG[1] + (LIGHT_BL[1] - CBG[1]) * t).astype('uint8')
B = (CBG[2] + (LIGHT_BL[2] - CBG[2]) * t).astype('uint8')
img = Image.fromarray(np.dstack([R, G, B]), "RGB").convert("RGBA")

# ═══════════════════════════════════════════════════════════════════════
# 2. Soft blobs for depth
# ═══════════════════════════════════════════════════════════════════════
def soft_blob(base, cx, cy, r, color, alpha):
    layer = Image.new("RGBA", base.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.ellipse([cx-r, cy-r, cx+r, cy+r],
              fill=(color[0], color[1], color[2], alpha))
    layer = layer.filter(ImageFilter.GaussianBlur(r * 0.42))
    base.alpha_composite(layer)

soft_blob(img,  300, 1100, 700,  MBLUE,    40)
soft_blob(img, 2200,  200, 700,  BLUE,     35)
soft_blob(img, 2000, 1300, 600,  LIGHT_BL, 110)
soft_blob(img,  200,  300, 500,  SOFT_BLUE,120)
soft_blob(img, 1280,  720, 800,  WHITE,    55)   # vùng sáng ở giữa cho card

# ═══════════════════════════════════════════════════════════════════════
# 3. Hexagon grid mờ
# ═══════════════════════════════════════════════════════════════════════
hexes = Image.new("RGBA", img.size, (0, 0, 0, 0))
hxd   = ImageDraw.Draw(hexes)
hex_size = 80
hw = hex_size * math.sqrt(3)
hh = hex_size * 1.5
for row in range(-2, int(H/hh) + 4):
    for col in range(-2, int(W/hw) + 4):
        cxh = col * hw + (hw/2 if row % 2 else 0)
        cyh = row * hh
        pts = [
            (cxh + hex_size * math.cos(math.radians(60*k + 30)),
             cyh + hex_size * math.sin(math.radians(60*k + 30)))
            for k in range(6)
        ]
        hxd.polygon(pts, outline=(25, 118, 210, 16), width=1)
img.alpha_composite(hexes)

# ═══════════════════════════════════════════════════════════════════════
# 4. Các icon helper
# ═══════════════════════════════════════════════════════════════════════
def med_cross(d, cx, cy, s, color, alpha, ring=False, ring_color=None):
    arm, thk = s, s / 3
    d.rounded_rectangle([cx-arm, cy-thk, cx+arm, cy+thk], radius=thk*0.35,
                        fill=(color[0], color[1], color[2], alpha))
    d.rounded_rectangle([cx-thk, cy-arm, cx+thk, cy+arm], radius=thk*0.35,
                        fill=(color[0], color[1], color[2], alpha))
    if ring:
        rc = ring_color or color
        d.ellipse([cx - s*1.6, cy - s*1.6, cx + s*1.6, cy + s*1.6],
                  outline=(rc[0], rc[1], rc[2], alpha), width=4)

def heart(d, cx, cy, s, color, alpha):
    r = s / 2
    d.ellipse([cx - s + 3, cy - r, cx + 3,      cy + r], fill=(color[0], color[1], color[2], alpha))
    d.ellipse([cx - 3,     cy - r, cx + s - 3,  cy + r], fill=(color[0], color[1], color[2], alpha))
    d.polygon([
        (cx - s + 2, cy + r * 0.3),
        (cx + s - 2, cy + r * 0.3),
        (cx,         cy + s * 1.1)
    ], fill=(color[0], color[1], color[2], alpha))

def pill(d, cx, cy, s, c1, c2, alpha, angle=25):
    """Viên thuốc 2 màu — xoay nhẹ."""
    tmp = Image.new("RGBA", (int(s*3), int(s*1.4)), (0, 0, 0, 0))
    td  = ImageDraw.Draw(tmp)
    w, h = s*2.6, s*0.9
    rad  = h/2
    # nửa trái
    td.pieslice([0, 0, h, h], 90, 270, fill=(c1[0], c1[1], c1[2], alpha))
    td.rectangle([rad, 0, w/2, h], fill=(c1[0], c1[1], c1[2], alpha))
    # nửa phải
    td.rectangle([w/2, 0, w - rad, h], fill=(c2[0], c2[1], c2[2], alpha))
    td.pieslice([w - h, 0, w, h], 270, 90, fill=(c2[0], c2[1], c2[2], alpha))
    # viền chia
    td.line([(w/2, 0), (w/2, h)], fill=(0, 0, 0, 50), width=2)

    tmp = tmp.rotate(angle, resample=Image.BICUBIC, expand=True)
    # paste vào layer chính
    return tmp

def stethoscope(d, cx, cy, s, color, alpha):
    """Ống nghe: 2 nhánh dây + tai + đầu nghe hình tròn."""
    w = max(3, int(s/10))
    # Khung dây chữ Y
    # Left ear tip
    d.ellipse([cx - s*1.0 - 8, cy - s*0.7 - 8,
               cx - s*1.0 + 8, cy - s*0.7 + 8],
              fill=(color[0], color[1], color[2], alpha))
    # Right ear tip
    d.ellipse([cx + s*1.0 - 8, cy - s*0.7 - 8,
               cx + s*1.0 + 8, cy - s*0.7 + 8],
              fill=(color[0], color[1], color[2], alpha))
    # Tubing — curves
    d.arc([cx - s*1.1, cy - s*0.85, cx - s*0.15, cy + s*0.5],
          start=0, end=180, fill=(color[0], color[1], color[2], alpha), width=w)
    d.arc([cx + s*0.15, cy - s*0.85, cx + s*1.1, cy + s*0.5],
          start=0, end=180, fill=(color[0], color[1], color[2], alpha), width=w)
    # Connecting down line
    d.line([(cx, cy + s*0.2), (cx, cy + s*0.9)],
           fill=(color[0], color[1], color[2], alpha), width=w)
    # Chest piece
    d.ellipse([cx - s*0.35, cy + s*0.7, cx + s*0.35, cy + s*1.4],
              outline=(color[0], color[1], color[2], alpha), width=w+2)
    d.ellipse([cx - s*0.22, cy + s*0.82, cx + s*0.22, cy + s*1.27],
              fill=(color[0], color[1], color[2], alpha))

def bhyt_card(d, cx, cy, w, h, bg, fg, alpha):
    """Thẻ BHYT stylized — chữ nhật bo tròn với cross đỏ + chữ BHYT."""
    # Body
    d.rounded_rectangle([cx - w/2, cy - h/2, cx + w/2, cy + h/2],
                        radius=h*0.12,
                        fill=(bg[0], bg[1], bg[2], alpha),
                        outline=(BLUE[0], BLUE[1], BLUE[2], min(255, alpha + 60)),
                        width=3)
    # Thẻ header strip
    d.rounded_rectangle([cx - w/2, cy - h/2, cx + w/2, cy - h/2 + h*0.3],
                        radius=h*0.12,
                        fill=(BLUE[0], BLUE[1], BLUE[2], alpha))
    # Fix lower corners của header (không bo)
    d.rectangle([cx - w/2, cy - h/2 + h*0.18, cx + w/2, cy - h/2 + h*0.3],
                fill=(BLUE[0], BLUE[1], BLUE[2], alpha))
    # Chữ "BHYT" trong header
    # Red medical cross bên phải
    cxh = cx + w*0.38
    cyh = cy - h*0.05
    med_cross(d, cxh, cyh, int(h*0.15), RED, min(255, alpha + 40))
    # Vạch kẻ mô phỏng số thẻ
    for i, yoff in enumerate([h*0.1, h*0.22, h*0.34]):
        ln_w = w * (0.5 if i % 2 else 0.65)
        d.rounded_rectangle([cx - w*0.4, cy + yoff - 4,
                             cx - w*0.4 + ln_w, cy + yoff + 4],
                            radius=3,
                            fill=(BLUE[0], BLUE[1], BLUE[2], int(alpha*0.55)))

# ═══════════════════════════════════════════════════════════════════════
# 5. Hero artwork — BHYT Card + Big Cross + Orbit + Stethoscope cluster
# ═══════════════════════════════════════════════════════════════════════
hero = Image.new("RGBA", img.size, (0, 0, 0, 0))
hd   = ImageDraw.Draw(hero)

# Cluster 1: BHYT card + stethoscope (top-right)
card_cx, card_cy = int(W * 0.78), int(H * 0.32)
bhyt_card(hd, card_cx, card_cy, 480, 300, WHITE, BLUE, 135)
# Stethoscope ôm thẻ BHYT
stethoscope(hd, card_cx - 360, card_cy - 80, 180, BLUE, 130)

# Orbit rings quanh hero
for r_ring, a_ring in [(420, 45), (540, 35), (680, 26), (820, 18)]:
    hd.ellipse([card_cx - r_ring, card_cy - r_ring,
                card_cx + r_ring, card_cy + r_ring],
               outline=(25, 118, 210, a_ring), width=2)

# Cluster 2: Large medical cross with ring + heart (left)
left_cx, left_cy = int(W * 0.24), int(H * 0.68)
med_cross(hd, left_cx, left_cy, 120, RED, 130, ring=True, ring_color=BLUE)
heart(hd, left_cx + 250, left_cy - 40, 90, PINK, 170)
# Pulse line heart → cross
hd.line([(left_cx + 300, left_cy + 30), (left_cx + 180, left_cy + 30)],
        fill=(BLUE[0], BLUE[1], BLUE[2], 100), width=3)

img.alpha_composite(hero)

# ═══════════════════════════════════════════════════════════════════════
# 6. Pills (layer riêng vì cần rotate)
# ═══════════════════════════════════════════════════════════════════════
pl = Image.new("RGBA", img.size, (0, 0, 0, 0))
pld = ImageDraw.Draw(pl)

# Pill 1 — blue/white
p1 = pill(pld, 0, 0, 40, BLUE, WHITE, 160, angle=30)
pl.alpha_composite(p1, (int(W*0.15),  int(H*0.25)))
# Pill 2 — red/white
p2 = pill(pld, 0, 0, 34, RED, WHITE, 150, angle=-18)
pl.alpha_composite(p2, (int(W*0.88),  int(H*0.78)))
# Pill 3 — small, blue/blue
p3 = pill(pld, 0, 0, 28, MBLUE, SOFT_BLUE, 140, angle=45)
pl.alpha_composite(p3, (int(W*0.62),  int(H*0.18)))

img.alpha_composite(pl)

# ═══════════════════════════════════════════════════════════════════════
# 7. Rải icon nhỏ BHYT (tránh giữa ảnh)
# ═══════════════════════════════════════════════════════════════════════
def in_center_card(x, y, pad=480):
    return (W/2 - pad < x < W/2 + pad) and (H/2 - pad*1.1 < y < H/2 + pad*1.1)

small = Image.new("RGBA", img.size, (0, 0, 0, 0))
sd = ImageDraw.Draw(small)

items = [
    ("cross", RED,    36), ("cross", BLUE, 44), ("cross", MBLUE, 30),
    ("cross", BLUE,   50), ("cross", RED,  32),
    ("heart", PINK,   44), ("heart", RED,  30), ("heart", PINK, 36),
    ("cross", MBLUE,  28), ("cross", BLUE, 40),
    ("heart", (244, 143, 177), 32),
    ("cross", RED,    24),
]

placed = []
def far_ok(x, y, md=220):
    return all((x-px)**2 + (y-py)**2 >= md*md for px, py in placed)

for kind, color, size in items:
    for _ in range(80):
        x = random.randint(size + 50, W - size - 50)
        y = random.randint(size + 50, H - size - 50)
        if in_center_card(x, y):  continue
        if not far_ok(x, y):      continue
        placed.append((x, y))
        break
    else:
        continue
    alpha = random.randint(70, 130)
    if   kind == "cross": med_cross(sd, x, y, size, color, alpha)
    elif kind == "heart": heart    (sd, x, y, size, color, alpha)

img.alpha_composite(small)

# ═══════════════════════════════════════════════════════════════════════
# 8. ECG line xuyên ngang
# ═══════════════════════════════════════════════════════════════════════
ecg = Image.new("RGBA", img.size, (0, 0, 0, 0))
ed  = ImageDraw.Draw(ecg)
def ecg_pattern(y_center, amp, color, width):
    pts = []
    step = 18
    pattern = [
        (0, 0), (step, 0), (step*2, 0),
        (step*2.3, -amp*0.15),
        (step*2.6, 0),
        (step*2.9, amp*0.2),
        (step*3.0, -amp*1.2),
        (step*3.1, amp*0.8),
        (step*3.3, 0),
        (step*3.8, -amp*0.3),
        (step*4.1, 0),
        (step*5.5, 0), (step*7, 0),
    ]
    pw = step * 7
    x = 0
    while x < W + pw:
        for dx, dy in pattern:
            pts.append((x + dx, y_center + dy))
        x += pw
    ed.line(pts, fill=color, width=width, joint="curve")

ecg_pattern(H - 100, 55, (25, 118, 210, 100), 3)
ecg_pattern(H - 95,  55, (100, 181, 246, 70), 1)
img.alpha_composite(ecg)

# ═══════════════════════════════════════════════════════════════════════
# 9. Subtle text accent (dưới cùng) — QĐ references
# ═══════════════════════════════════════════════════════════════════════
def find_font(candidates, size):
    for p in candidates:
        if os.path.exists(p):
            try:    return ImageFont.truetype(p, size)
            except: pass
    return ImageFont.load_default()

font_tag = find_font([
    r"C:\Windows\Fonts\segoeui.ttf",
    r"C:\Windows\Fonts\arial.ttf",
    "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
], size=56)

tagline = "Bảo Hiểm Y Tế  •  Health Insurance  •  QĐ 4750/QĐ-BYT  •  QĐ 130/QĐ-BYT"
tag_layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
tld = ImageDraw.Draw(tag_layer)
bbox = tld.textbbox((0, 0), tagline, font=font_tag)
tw = bbox[2] - bbox[0]
tld.text(((W - tw)/2, H - 50 - 35), tagline, font=font_tag,
         fill=(25, 118, 210, 90))
img.alpha_composite(tag_layer)

# ═══════════════════════════════════════════════════════════════════════
# 10. Vignette nhẹ ở viền
# ═══════════════════════════════════════════════════════════════════════
vg = Image.new("RGBA", img.size, (0, 0, 0, 0))
vd = ImageDraw.Draw(vg)
for i in range(70):
    a = int(30 * (1 - i / 70))
    vd.line([(0, i), (W, i)],             fill=(13, 71, 161, a))
    vd.line([(0, H - 1 - i), (W, H - 1 - i)], fill=(13, 71, 161, a))
img.alpha_composite(vg)

# ═══════════════════════════════════════════════════════════════════════
# Save
# ═══════════════════════════════════════════════════════════════════════
img.convert("RGB").save(OUT, "PNG", optimize=True)
print("OK ->", OUT)
