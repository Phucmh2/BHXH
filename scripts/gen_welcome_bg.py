"""
Tạo ảnh nền chuyên nghiệp cho trang Welcome (sau khi đăng nhập).

Chủ đề:   Bảo hiểm Xã hội (BHXH)
Tông màu: Nhẹ, sáng, hợp nền content #F5F7FA với điểm nhấn xanh dương
Đặc điểm: Watermark lớn "FHC.eXMLCheckData" chìm vào nền
Kích thước: 2560x1440 (retina-ready)
Output:   wwwroot/images/welcome_bg.png
"""
import math
import os
import random
from PIL import Image, ImageDraw, ImageFilter, ImageFont

W, H  = 2560, 1440
OUT   = r"D:\00.Work\09.Project\AI\BHXH\src\QD4750Validator.Web\wwwroot\images\welcome_bg.png"
TEXT  = "FHC.eXMLCheckData"

# Palette — nhẹ, sáng, đồng bộ theme
CBG       = (245, 247, 250)   # #F5F7FA content-bg
SOFT_BLUE = (227, 242, 253)   # #E3F2FD
LIGHT_BL  = (187, 222, 251)   # #BBDEFB
MBLUE     = (100, 181, 246)   # #64B5F6
BLUE      = (25,  118, 210)   # #1976D2
NAVY      = (13,  71,  161)   # #0D47A1
GREEN     = (102, 187, 106)   # soft green (BHXH success accent)
WHITE     = (255, 255, 255)

random.seed(11)

# ═══════════════════════════════════════════════════════════════════════════
# 1. Base gradient — sáng và nhẹ
# ═══════════════════════════════════════════════════════════════════════════
import numpy as np
y, x = np.mgrid[0:H, 0:W]
# Radial-like: sáng hơn ở trung tâm, xanh nhạt ở viền
cx, cy = W * 0.65, H * 0.35
d = np.sqrt((x - cx)**2 + (y - cy)**2) / math.sqrt(W*W + H*H)
t = np.clip(d * 1.6, 0, 1)  # 0 center, 1 far corner

def blend(a, b, r):
    return (a[0] + (b[0]-a[0])*r,
            a[1] + (b[1]-a[1])*r,
            a[2] + (b[2]-a[2])*r)

R = (CBG[0] + (LIGHT_BL[0] - CBG[0]) * t).astype('uint8')
G = (CBG[1] + (LIGHT_BL[1] - CBG[1]) * t).astype('uint8')
B = (CBG[2] + (LIGHT_BL[2] - CBG[2]) * t).astype('uint8')

img = Image.fromarray(np.dstack([R, G, B]), "RGB").convert("RGBA")

# ═══════════════════════════════════════════════════════════════════════════
# 2. Các vùng sáng/đậm mờ để tạo chiều sâu
# ═══════════════════════════════════════════════════════════════════════════
def soft_blob(base, cx, cy, r, color, alpha):
    layer = Image.new("RGBA", base.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.ellipse([cx-r, cy-r, cx+r, cy+r],
              fill=(color[0], color[1], color[2], alpha))
    layer = layer.filter(ImageFilter.GaussianBlur(r * 0.4))
    base.alpha_composite(layer)

soft_blob(img, 250,  250,  800, MBLUE,  40)   # top-left glow
soft_blob(img, 2300, 1200, 700, BLUE,   30)   # bottom-right
soft_blob(img, 1800, 300,  500, LIGHT_BL, 100) # top-right bright
soft_blob(img, 400,  1200, 600, SOFT_BLUE, 90) # bottom-left

# ═══════════════════════════════════════════════════════════════════════════
# 3. Watermark phụ (2 dòng, căn giữa) — theo yêu cầu mới không dùng
#    watermark chính "FHC.eXMLCheckData" nữa.
# ═══════════════════════════════════════════════════════════════════════════
def find_font(candidates, size):
    for p in candidates:
        if os.path.exists(p):
            try:    return ImageFont.truetype(p, size)
            except: pass
    return ImageFont.load_default()

font_mid = find_font([
    r"C:\Windows\Fonts\segoeuib.ttf",
    r"C:\Windows\Fonts\arialbd.ttf",
    r"C:\Windows\Fonts\segoeui.ttf",
    r"C:\Windows\Fonts\arial.ttf",
    "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
], size=96)

font_tag = find_font([
    r"C:\Windows\Fonts\segoeui.ttf",
    r"C:\Windows\Fonts\arial.ttf",
    "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
], size=56)

def draw_centered_text(base, text, font, y, color, alpha):
    tmp = Image.new("RGBA", base.size, (0, 0, 0, 0))
    td  = ImageDraw.Draw(tmp)
    bbox = td.textbbox((0, 0), text, font=font)
    tw   = bbox[2] - bbox[0]
    x    = (W - tw) / 2 - bbox[0]
    # Highlight trắng nhẹ bên dưới-phải (hiệu ứng chìm)
    td.text((x + 2, y + 2), text, font=font, fill=(255, 255, 255, 140))
    # Body xanh đậm
    td.text((x, y),         text, font=font, fill=(color[0], color[1], color[2], alpha))
    base.alpha_composite(tmp)

# Dòng 1 — slogan
draw_centered_text(img, "BẢO HIỂM XÃ HỘI — SOCIAL INSURANCE",
                   font_mid, y=int(H * 0.73),
                   color=(25, 118, 210), alpha=150)

# Dòng 2 — danh sách văn bản căn cứ (đã thêm QĐ 3176)
draw_centered_text(img,
    "QĐ 130/QĐ-BYT  •  QĐ 4750/QĐ-BYT  •  QĐ 3176  •  Thông Tư 12  •  BHXH Việt Nam",
    font_tag, y=int(H * 0.80),
    color=(21, 101, 192), alpha=130)

# ═══════════════════════════════════════════════════════════════════════════
# 4. Biểu tượng BHXH lớn (hero) — shield ôm gia đình
# ═══════════════════════════════════════════════════════════════════════════
hero = Image.new("RGBA", img.size, (0, 0, 0, 0))
hd   = ImageDraw.Draw(hero)

def draw_shield(d, cx, cy, s, color, alpha, outline_only=False):
    w, h = s, s * 1.25
    pts = [
        (cx - w,       cy - h * 0.6),
        (cx + w,       cy - h * 0.6),
        (cx + w,       cy + h * 0.05),
        (cx + w * 0.65, cy + h * 0.45),
        (cx,           cy + h * 0.6),
        (cx - w * 0.65, cy + h * 0.45),
        (cx - w,       cy + h * 0.05),
    ]
    if outline_only:
        d.polygon(pts, outline=(color[0], color[1], color[2], alpha), width=4)
    else:
        d.polygon(pts, fill=(color[0], color[1], color[2], alpha))

def draw_people_silhouette(d, cx, cy, scale=1.0, color=(255,255,255), alpha=200):
    """Vẽ 3 người đứng cạnh nhau (biểu tượng gia đình / cộng đồng BHXH)"""
    # Adult center (lớn)
    head_r = 14 * scale
    d.ellipse([cx - head_r, cy - head_r - 40*scale,
               cx + head_r, cy + head_r - 40*scale],
              fill=(color[0], color[1], color[2], alpha))
    # Body (trapezoid)
    d.polygon([
        (cx - 24*scale, cy + 50*scale),
        (cx + 24*scale, cy + 50*scale),
        (cx + 18*scale, cy - 20*scale),
        (cx - 18*scale, cy - 20*scale),
    ], fill=(color[0], color[1], color[2], alpha))

    # Child left
    cx2 = cx - 50*scale
    d.ellipse([cx2 - 10*scale, cy - 10*scale - 25*scale,
               cx2 + 10*scale, cy + 10*scale - 25*scale],
              fill=(color[0], color[1], color[2], alpha))
    d.polygon([
        (cx2 - 16*scale, cy + 50*scale),
        (cx2 + 16*scale, cy + 50*scale),
        (cx2 + 12*scale, cy - 10*scale),
        (cx2 - 12*scale, cy - 10*scale),
    ], fill=(color[0], color[1], color[2], alpha))

    # Adult right
    cx3 = cx + 50*scale
    d.ellipse([cx3 - 12*scale, cy - 12*scale - 35*scale,
               cx3 + 12*scale, cy + 12*scale - 35*scale],
              fill=(color[0], color[1], color[2], alpha))
    d.polygon([
        (cx3 - 20*scale, cy + 50*scale),
        (cx3 + 20*scale, cy + 50*scale),
        (cx3 + 16*scale, cy - 15*scale),
        (cx3 - 16*scale, cy - 15*scale),
    ], fill=(color[0], color[1], color[2], alpha))

# Shield + people (ở góc phải)
h_cx, h_cy = int(W * 0.82), int(H * 0.35)
draw_shield(hd, h_cx, h_cy, 260, MBLUE, 55)
draw_shield(hd, h_cx, h_cy, 260, BLUE, 120, outline_only=True)
draw_people_silhouette(hd, h_cx, h_cy + 30, scale=1.6, color=WHITE, alpha=180)

# Orbit rings
for r_ring, a_ring in [(420, 35), (520, 28), (620, 22), (720, 18)]:
    hd.ellipse([h_cx - r_ring, h_cy - r_ring, h_cx + r_ring, h_cy + r_ring],
               outline=(25, 118, 210, a_ring), width=2)

img.alpha_composite(hero)

# ═══════════════════════════════════════════════════════════════════════════
# 5. Các icon BHXH rải rác: checkmark, document, cross, heart, umbrella, hands
# ═══════════════════════════════════════════════════════════════════════════
icons = Image.new("RGBA", img.size, (0, 0, 0, 0))

def draw_medical_cross(d, cx, cy, s, color, alpha):
    arm = s
    thk = s / 3
    d.rounded_rectangle([cx-arm, cy-thk, cx+arm, cy+thk],
                        radius=thk*0.3,
                        fill=(color[0], color[1], color[2], alpha))
    d.rounded_rectangle([cx-thk, cy-arm, cx+thk, cy+arm],
                        radius=thk*0.3,
                        fill=(color[0], color[1], color[2], alpha))

def draw_document(d, cx, cy, s, color, alpha):
    """Tài liệu/hồ sơ — biểu tượng thẻ BHYT/sổ BHXH"""
    w, h = s, s * 1.3
    # Body
    d.rounded_rectangle([cx - w/2, cy - h/2, cx + w/2, cy + h/2],
                        radius=s*0.1,
                        fill=(color[0], color[1], color[2], alpha))
    # Lines (representing text)
    for i, off in enumerate([-0.25, -0.08, 0.08, 0.25]):
        ln_w = w * (0.55 if i % 2 else 0.7)
        d.line([(cx - ln_w/2, cy + off * h),
                (cx + ln_w/2, cy + off * h)],
               fill=(255, 255, 255, min(255, alpha + 60)), width=max(2, int(s/30)))

def draw_check_badge(d, cx, cy, s, color, alpha):
    """Dấu tick trong vòng tròn — duyệt / xác nhận"""
    d.ellipse([cx - s, cy - s, cx + s, cy + s],
              fill=(color[0], color[1], color[2], alpha))
    # Check mark
    pw = max(3, int(s / 8))
    d.line([(cx - s*0.45, cy + s*0.05),
            (cx - s*0.1,  cy + s*0.35),
            (cx + s*0.5,  cy - s*0.3)],
           fill=(255, 255, 255, min(255, alpha + 80)), width=pw, joint="curve")

def draw_umbrella(d, cx, cy, s, color, alpha):
    """Ô che — biểu tượng bảo vệ của BHXH"""
    # Canopy (nửa trên hình tròn)
    d.pieslice([cx - s, cy - s, cx + s, cy + s], 180, 360,
               fill=(color[0], color[1], color[2], alpha))
    # Stick
    d.line([(cx, cy), (cx, cy + s * 0.9)],
           fill=(color[0], color[1], color[2], alpha), width=max(3, int(s/12)))
    # Handle curl
    d.arc([cx - s*0.25, cy + s*0.65, cx + s*0.1, cy + s*1.0],
          start=0, end=180,
          fill=(color[0], color[1], color[2], alpha), width=max(3, int(s/12)))

def draw_heart(d, cx, cy, s, color, alpha):
    r = s / 2
    d.ellipse([cx - s + 3, cy - r, cx + 3,       cy + r], fill=(color[0], color[1], color[2], alpha))
    d.ellipse([cx - 3,     cy - r, cx + s - 3,   cy + r], fill=(color[0], color[1], color[2], alpha))
    d.polygon([
        (cx - s + 2, cy + r * 0.3),
        (cx + s - 2, cy + r * 0.3),
        (cx,         cy + s * 1.1)
    ], fill=(color[0], color[1], color[2], alpha))

def draw_building(d, cx, cy, s, color, alpha):
    """Toà nhà BHXH — cơ quan"""
    w = s * 1.2; h = s * 1.4
    # Main body
    d.rectangle([cx - w/2, cy - h/2, cx + w/2, cy + h/2 - s*0.1],
                fill=(color[0], color[1], color[2], alpha))
    # Roof triangle
    d.polygon([
        (cx - w*0.6, cy - h/2),
        (cx + w*0.6, cy - h/2),
        (cx,         cy - h/2 - s*0.35)
    ], fill=(color[0], color[1], color[2], alpha))
    # Pillar hint — columns (white inside)
    col_w = w * 0.12
    for i in range(3):
        xc = cx - w*0.35 + i * (w*0.35)
        d.rectangle([xc - col_w/2, cy - h*0.25, xc + col_w/2, cy + h*0.35],
                    fill=(255, 255, 255, min(255, alpha + 80)))

dic = ImageDraw.Draw(icons)

# Tránh vùng text watermark phụ (2 dòng phía dưới giữa ảnh).
# Không còn watermark chính → phần trên/giữa trái có thể đặt icon thoải mái.
def avoid_center(x, y):
    # 2 dòng watermark phụ — từ y ≈ 0.72H đến 0.88H, rộng gần hết chiều ngang
    if 0.70 * H < y < 0.89 * H and 0.10 * W < x < 0.90 * W:
        return True
    return False

items = [
    ("cross",  (100, 181, 246), 50),
    ("cross",  (100, 181, 246), 38),
    ("doc",    (66,  165, 245), 46),
    ("doc",    (25,  118, 210), 42),
    ("check",  (102, 187, 106), 40),
    ("check",  (46,  125, 50),  36),
    ("umbrella", (25, 118, 210), 55),
    ("umbrella", (21, 101, 192), 45),
    ("heart",  (229, 115, 115), 42),
    ("heart",  (239, 83,  80),  38),
    ("building", (120, 144, 156), 50),
    ("building", (144, 164, 174), 44),
    ("cross",  (25, 118, 210), 60),
    ("doc",    (120, 144, 156), 55),
    ("check",  (102, 187, 106), 32),
]

placed = []
def far_enough(x, y, min_dist=240):
    return all((x-px)**2 + (y-py)**2 >= min_dist*min_dist for px, py in placed)

for kind, color, size in items:
    for _ in range(100):
        x = random.randint(size + 40, W - size - 40)
        y = random.randint(size + 40, H - size - 40)
        if avoid_center(x, y):     continue
        if not far_enough(x, y):   continue
        placed.append((x, y))
        break
    else:
        continue

    alpha = random.randint(55, 110)
    if   kind == "cross":    draw_medical_cross(dic, x, y, size, color, alpha)
    elif kind == "doc":      draw_document(dic,      x, y, size, color, alpha)
    elif kind == "check":    draw_check_badge(dic,   x, y, size, color, alpha)
    elif kind == "umbrella": draw_umbrella(dic,      x, y, size, color, alpha)
    elif kind == "heart":    draw_heart(dic,         x, y, size, color, alpha)
    elif kind == "building": draw_building(dic,      x, y, size, color, alpha)

img.alpha_composite(icons)

# ═══════════════════════════════════════════════════════════════════════════
# 6. ECG line tinh tế ở dưới (liên kết với chủ đề y tế)
# ═══════════════════════════════════════════════════════════════════════════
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

ecg_pattern(H - 120, 45, (25, 118, 210, 70), 2)
ecg_pattern(H - 115, 45, (100, 181, 246, 55), 1)
img.alpha_composite(ecg)

# ═══════════════════════════════════════════════════════════════════════════
# 7. Hexagon grid mờ nền — cảm giác có tổ chức / y khoa
# ═══════════════════════════════════════════════════════════════════════════
hexes = Image.new("RGBA", img.size, (0, 0, 0, 0))
hxd   = ImageDraw.Draw(hexes)
hex_size = 90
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
        hxd.polygon(pts, outline=(25, 118, 210, 14), width=1)
img.alpha_composite(hexes)

# ═══════════════════════════════════════════════════════════════════════════
# 8. Vignette nhẹ ở viền trên/dưới để depth
# ═══════════════════════════════════════════════════════════════════════════
vg = Image.new("RGBA", img.size, (0, 0, 0, 0))
vd = ImageDraw.Draw(vg)
for i in range(60):
    a = int(25 * (1 - i / 60))
    vd.line([(0, i), (W, i)],             fill=(13, 71, 161, a))
    vd.line([(0, H - 1 - i), (W, H - 1 - i)], fill=(13, 71, 161, a))
img.alpha_composite(vg)

# ═══════════════════════════════════════════════════════════════════════════
# Save
# ═══════════════════════════════════════════════════════════════════════════
img.convert("RGB").save(OUT, "PNG", optimize=True)
print("OK ->", OUT)
