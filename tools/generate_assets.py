# -*- coding: utf-8 -*-
"""Tekla Structures SteelStair: Transparan RGBA CAD semalari (EN + TR), dropdown ikonlari (80x40) ve katalog ikonu (96x96 BMP)."""
import math
import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ICON_DIR = os.path.join(ROOT, "src", "StairPlugin", "UI", "Resources", "Icons")
SCH_DIR = os.path.join(ROOT, "src", "StairPlugin", "UI", "Resources", "Schematics")
CAT_DIR = os.path.join(ROOT, "assets", "catalog")
for _d in (ICON_DIR, SCH_DIR, CAT_DIR):
    os.makedirs(_d, exist_ok=True)

# Temiz Tekla-tarzi CAD renk paleti (transparan arka plan uzerinde yuksek kontrast)
NAVY = (16, 42, 67, 255)
STEEL_DARK = (36, 59, 83, 255)
STEEL_MID = (72, 101, 129, 255)
STEEL_FILL = (214, 230, 245, 255)
STEEL_ACCENT = (59, 110, 165, 255)
LANDING_FILL = (190, 217, 242, 255)
SLAB_FILL = (218, 226, 235, 255)
SLAB_HATCH = (130, 148, 168, 255)
DIM = (201, 42, 42, 255)
WALK = (11, 114, 133, 255)
MUTED = (51, 65, 85, 255)
WHITE = (255, 255, 255, 255)
HEADER_BG = (27, 54, 93, 255)
CARD_BG = (248, 250, 252, 255)
CARD_BORDER = (180, 194, 210, 255)
TRANS = (0, 0, 0, 0)
SS = 4  # 4x supersampling


def get_font(size_px, bold=False):
    candidates = (
        ["C:/Windows/Fonts/segoeuib.ttf", "C:/Windows/Fonts/arialbd.ttf"]
        if bold
        else ["C:/Windows/Fonts/segoeui.ttf", "C:/Windows/Fonts/arial.ttf"]
    )
    for p in candidates:
        if os.path.isfile(p):
            try:
                return ImageFont.truetype(p, int(round(size_px)))
            except Exception:
                pass
    return ImageFont.load_default()


class CadCanvas:
    def __init__(self, w, h, bg=TRANS):
        self.w, self.h = w, h
        self.img = Image.new("RGBA", (w * SS, h * SS), bg)
        self.d = ImageDraw.Draw(self.img)

    def _p(self, pts):
        return [(x * SS, y * SS) for x, y in pts]

    def line(self, pts, color=NAVY, width=1.4):
        self.d.line(self._p(pts), fill=color, width=max(1, int(round(width * SS))), joint="curve")

    def dashed_line(self, x0, y0, x1, y1, color=STEEL_MID, width=1.0, dash=5, gap=4):
        dx, dy = x1 - x0, y1 - y0
        dist = math.hypot(dx, dy)
        if dist < 1e-3:
            return
        ux, uy = dx / dist, dy / dist
        pos = 0.0
        while pos < dist:
            end = min(dist, pos + dash)
            self.line([(x0 + ux * pos, y0 + uy * pos), (x0 + ux * end, y0 + uy * end)], color, width)
            pos += dash + gap

    def poly(self, pts, fill=STEEL_FILL, outline=NAVY, width=1.4):
        if fill is not None:
            self.d.polygon(self._p(pts), fill=fill)
        if outline is not None:
            self.line(list(pts) + [pts[0]], outline, width)

    def rect(self, x0, y0, x1, y1, fill=STEEL_FILL, outline=NAVY, width=1.4):
        self.poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], fill, outline, width)

    def circle(self, cx, cy, r, fill=None, outline=NAVY, width=1.2):
        box = [(cx - r) * SS, (cy - r) * SS, (cx + r) * SS, (cy + r) * SS]
        self.d.ellipse(box, fill=fill, outline=outline, width=max(1, int(round(width * SS))))

    def hatched_slab(self, x0, y0, x1, y1):
        self.rect(x0, y0, x1, y1, SLAB_FILL, STEEL_DARK, 1.2)
        step = 7
        h = y1 - y0
        x = x0 - h
        while x < x1:
            ax, ay = x, y1
            bx, by = x + h, y0
            if ax < x0:
                ay -= (x0 - ax)
                ax = x0
            if bx > x1:
                by += (bx - x1)
                bx = x1
            if ax <= x1 and bx >= x0:
                self.line([(ax, ay), (bx, by)], SLAB_HATCH, 0.75)
            x += step

    def text(self, x, y, s, size=11, color=NAVY, bold=False, anchor="mm"):
        f = get_font(size * SS, bold)
        self.d.text((x * SS, y * SS), s, fill=color, font=f, anchor=anchor)

    def arrow_head(self, x, y, angle_rad, color=DIM, size=5.8):
        p1 = (x - size * math.cos(angle_rad - 0.36), y - size * math.sin(angle_rad - 0.36))
        p2 = (x - size * math.cos(angle_rad + 0.36), y - size * math.sin(angle_rad + 0.36))
        self.d.polygon(self._p([(x, y), p1, p2]), fill=color)

    def walk_arrow(self, pts, color=WALK, width=1.7, head=6.0):
        self.circle(pts[0][0], pts[0][1], 2.6, fill=color, outline=color, width=1.0)
        self.line(pts, color, width)
        a = math.atan2(pts[-1][1] - pts[-2][1], pts[-1][0] - pts[-2][0])
        self.arrow_head(pts[-1][0], pts[-1][1], a, color, head)

    def dim_h(self, x0, x1, y, label, ext_y=None, label_dy=-9, size=10.5):
        if ext_y is not None:
            s = 1 if y > ext_y else -1
            self.line([(x0, ext_y), (x0, y + 4 * s)], DIM, 0.8)
            self.line([(x1, ext_y), (x1, y + 4 * s)], DIM, 0.8)
        self.line([(x0, y), (x1, y)], DIM, 1.05)
        self.arrow_head(x0, y, math.pi, DIM, 5.5)
        self.arrow_head(x1, y, 0.0, DIM, 5.5)
        if label:
            self.text((x0 + x1) / 2.0, y + label_dy, label, size=size, color=DIM, bold=True)

    def dim_v(self, x, y0, y1, label, ext_x=None, label_dx=-14, size=10.5):
        if ext_x is not None:
            s = 1 if x > ext_x else -1
            self.line([(ext_x, y0), (x + 4 * s, y0)], DIM, 0.8)
            self.line([(ext_x, y1), (x + 4 * s, y1)], DIM, 0.8)
        self.line([(x, y0), (x, y1)], DIM, 1.05)
        self.arrow_head(x, y0, -math.pi / 2.0, DIM, 5.5)
        self.arrow_head(x, y1, math.pi / 2.0, DIM, 5.5)
        if label:
            self.text(x + label_dx, (y0 + y1) / 2.0, label, size=size, color=DIM, bold=True)

    def level_mark(self, x, y, label, right=True):
        s = 1 if right else -1
        self.poly([(x, y), (x - 5, y - 7), (x + 5, y - 7)], fill=DIM, outline=DIM, width=0.8)
        self.line([(x, y), (x + 26 * s, y)], DIM, 1.05)
        self.text(x + 15 * s, y - 10, label, size=9.5, color=DIM, bold=True)

    def save(self, path, bmp=False):
        im = self.img.resize((self.w, self.h), Image.Resampling.LANCZOS)
        if bmp:
            im.convert("RGB").save(path, "BMP")
        else:
            im.save(path, "PNG")


def clip_ray_to_square(cx, cy, angle_rad, x0, y0, x1, y1):
    dx, dy = math.cos(angle_rad), math.sin(angle_rad)
    t_best = 1e9
    if abs(dx) > 1e-9:
        for bx in (x0, x1):
            t = (bx - cx) / dx
            if t > 1e-6:
                yy = cy + t * dy
                if y0 - 1e-4 <= yy <= y1 + 1e-4 and t < t_best:
                    t_best = t
    if abs(dy) > 1e-9:
        for by in (y0, y1):
            t = (by - cy) / dy
            if t > 1e-6:
                xx = cx + t * dx
                if x0 - 1e-4 <= xx <= x1 + 1e-4 and t < t_best:
                    t_best = t
    return (cx + t_best * dx, cy + t_best * dy)


def draw_side_flight(c, x0, y0, steps, sw, sh, mode="mono", show_pedestals=True):
    tread_h = 4.0
    if mode in ("mono", "dual"):
        sx0, sy0 = x0 + sw * 0.45, y0
        sx1, sy1 = x0 + steps * sw, y0 - steps * sh + sh * 0.35
        ang = math.atan2(sy1 - sy0, sx1 - sx0)
        nx, ny = -math.sin(ang), math.cos(ang)
        thick = 11.0 if mode == "mono" else 8.5
        poly = [
            (sx0, sy0),
            (sx1, sy1),
            (sx1 + nx * thick, sy1 + ny * thick),
            (sx0 + nx * thick, sy0 + ny * thick),
        ]
        c.poly(poly, STEEL_ACCENT if mode == "mono" else STEEL_FILL, NAVY, 1.3)
        if mode == "dual":
            c.dashed_line(sx0 + nx * 4, sy0 + ny * 4, sx1 + nx * 4, sy1 + ny * 4, NAVY, 0.9, 4, 3)
        if show_pedestals:
            for i in range(steps):
                xm = x0 + (i + 0.5) * sw
                yt = y0 - (i + 1) * sh + tread_h
                t = (xm - sx0) / max(1e-6, sx1 - sx0)
                ys = sy0 + t * (sy1 - sy0)
                if ys > yt + 1:
                    c.rect(xm - 2.2, yt, xm + 2.2, ys, STEEL_MID, NAVY, 0.8)
    elif mode == "plate_straight":
        sx0, sy0 = x0, y0
        sx1, sy1 = x0 + steps * sw, y0 - steps * sh
        ang = math.atan2(sy1 - sy0, sx1 - sx0)
        nx, ny = -math.sin(ang), math.cos(ang)
        up, dn = 11.0, 14.0
        poly = [
            (sx0 - nx * up, sy0 - ny * up),
            (sx1 - nx * up, sy1 - ny * up),
            (sx1 + nx * dn, sy1 + ny * dn),
            (sx0 + nx * dn, sy0 + ny * dn),
        ]
        c.poly(poly, STEEL_FILL, NAVY, 1.4)
    elif mode == "plate_sawtooth":
        pts = [(x0, y0)]
        for i in range(steps):
            tx = x0 + i * sw
            ty = y0 - (i + 1) * sh
            pts.append((tx, ty + tread_h))
            pts.append((tx + sw, ty + tread_h))
        sx1, sy1 = x0 + steps * sw, y0 - steps * sh + tread_h
        ang = math.atan2(-steps * sh, steps * sw)
        nx, ny = -math.sin(ang), math.cos(ang)
        dn = 16.0
        pts.append((sx1 + nx * dn, sy1 + ny * dn))
        pts.append((x0 + nx * dn + 12, y0 + 2))
        c.poly(pts, STEEL_FILL, NAVY, 1.4)

    for i in range(steps):
        tx = x0 + i * sw
        ty = y0 - (i + 1) * sh
        c.rect(tx - 2.5, ty, tx + sw, ty + tread_h, WHITE, NAVY, 1.2)


# ============================================================
# 1. DROPDOWN IKONLARI (80x40 px)
# ============================================================
def make_layout_icon(name):
    c = CadCanvas(80, 40, CARD_BG)
    c.rect(0.5, 0.5, 78.5, 38.5, CARD_BG, CARD_BORDER, 1.0)
    is_left = name.endswith("_left")

    if name == "layout_straight":
        c.rect(10, 11, 70, 29, STEEL_FILL, NAVY, 1.3)
        for i in range(1, 8):
            xx = 10 + i * (60.0 / 8.0)
            c.line([(xx, 11), (xx, 29)], STEEL_MID, 0.8)
        c.walk_arrow([(14, 20), (66, 20)], WALK, 1.5, 4.5)
    elif name == "layout_straight_landing":
        c.rect(6, 11, 28, 29, STEEL_FILL, NAVY, 1.2)
        c.rect(28, 11, 52, 29, LANDING_FILL, NAVY, 1.2)
        c.rect(52, 11, 74, 29, STEEL_FILL, NAVY, 1.2)
        for i in range(1, 3):
            c.line([(6 + i * 7.3, 11), (6 + i * 7.3, 29)], STEEL_MID, 0.7)
            c.line([(52 + i * 7.3, 11), (52 + i * 7.3, 29)], STEEL_MID, 0.7)
        c.walk_arrow([(10, 20), (70, 20)], WALK, 1.5, 4.5)
    elif "90_landing" in name:
        if not is_left:
            c.rect(8, 6, 46, 20, STEEL_FILL, NAVY, 1.2)
            for i in range(1, 5):
                c.line([(8 + i * 7.6, 6), (8 + i * 7.6, 20)], STEEL_MID, 0.7)
            c.rect(46, 6, 64, 20, LANDING_FILL, NAVY, 1.2)
            c.rect(46, 20, 64, 35, STEEL_FILL, NAVY, 1.2)
            for i in range(1, 3):
                c.line([(46, 20 + i * 5), (64, 20 + i * 5)], STEEL_MID, 0.7)
            c.walk_arrow([(12, 13), (55, 13), (55, 33)], WALK, 1.4, 4.2)
        else:
            c.rect(8, 20, 46, 34, STEEL_FILL, NAVY, 1.2)
            for i in range(1, 5):
                c.line([(8 + i * 7.6, 20), (8 + i * 7.6, 34)], STEEL_MID, 0.7)
            c.rect(46, 20, 64, 34, LANDING_FILL, NAVY, 1.2)
            c.rect(46, 5, 64, 20, STEEL_FILL, NAVY, 1.2)
            for i in range(1, 3):
                c.line([(46, 5 + i * 5), (64, 5 + i * 5)], STEEL_MID, 0.7)
            c.walk_arrow([(12, 27), (55, 27), (55, 7)], WALK, 1.4, 4.2)
    elif "90_winder" in name:
        n = 3 if "winder3" in name else 4
        if not is_left:
            c.rect(8, 6, 44, 20, STEEL_FILL, NAVY, 1.2)
            for i in range(1, 5):
                c.line([(8 + i * 7.2, 6), (8 + i * 7.2, 20)], STEEL_MID, 0.7)
            x0, y0, x1, y1 = 44, 6, 62, 20
            c.rect(x0, y0, x1, y1, LANDING_FILL, NAVY, 1.2)
            cx, cy = x0, y1
            for k in range(1, n):
                ang = -math.radians(90.0 * k / n)
                ex, ey = clip_ray_to_square(cx, cy, ang, x0, y0, x1, y1)
                c.line([(cx, cy), (ex, ey)], NAVY, 0.9)
            c.rect(44, 20, 62, 35, STEEL_FILL, NAVY, 1.2)
            for i in range(1, 3):
                c.line([(44, 20 + i * 5), (62, 20 + i * 5)], STEEL_MID, 0.7)
            c.walk_arrow([(12, 13), (53, 13), (53, 33)], WALK, 1.4, 4.2)
        else:
            c.rect(8, 20, 44, 34, STEEL_FILL, NAVY, 1.2)
            for i in range(1, 5):
                c.line([(8 + i * 7.2, 20), (8 + i * 7.2, 34)], STEEL_MID, 0.7)
            x0, y0, x1, y1 = 44, 20, 62, 34
            c.rect(x0, y0, x1, y1, LANDING_FILL, NAVY, 1.2)
            cx, cy = x0, y0
            for k in range(1, n):
                ang = math.radians(90.0 * k / n)
                ex, ey = clip_ray_to_square(cx, cy, ang, x0, y0, x1, y1)
                c.line([(cx, cy), (ex, ey)], NAVY, 0.9)
            c.rect(44, 5, 62, 20, STEEL_FILL, NAVY, 1.2)
            for i in range(1, 3):
                c.line([(44, 5 + i * 5), (62, 5 + i * 5)], STEEL_MID, 0.7)
            c.walk_arrow([(12, 27), (53, 27), (53, 7)], WALK, 1.4, 4.2)
        c.text(71, 20, str(n), size=9.5, color=DIM, bold=True)
    elif "180_landing" in name:
        c.rect(10, 5, 50, 17, STEEL_FILL, NAVY, 1.2)
        c.rect(10, 23, 50, 35, STEEL_FILL, NAVY, 1.2)
        for i in range(1, 6):
            xx = 10 + i * 8
            c.line([(xx, 5), (xx, 17)], STEEL_MID, 0.7)
            c.line([(xx, 23), (xx, 35)], STEEL_MID, 0.7)
        c.rect(50, 5, 68, 35, LANDING_FILL, NAVY, 1.2)
        if not is_left:
            c.walk_arrow([(14, 11), (59, 11), (59, 29), (14, 29)], WALK, 1.4, 4.0)
        else:
            c.walk_arrow([(14, 29), (59, 29), (59, 11), (14, 11)], WALK, 1.4, 4.0)

    c.save(os.path.join(ICON_DIR, name + ".png"))


def make_stringer_icon(name):
    c = CadCanvas(80, 40, CARD_BG)
    c.rect(0.5, 0.5, 78.5, 38.5, CARD_BG, CARD_BORDER, 1.0)
    if name == "stringer_monocoque":
        draw_side_flight(c, 5, 33, 4, 8, 5.5, "mono", show_pedestals=False)
        c.line([(43, 5), (43, 35)], CARD_BORDER, 0.8)
        c.rect(48, 12, 74, 16, WHITE, NAVY, 1.2)
        c.rect(57, 16, 65, 29, STEEL_ACCENT, NAVY, 1.2)
    elif name == "stringer_dualcoque":
        draw_side_flight(c, 5, 33, 4, 8, 5.5, "dual", show_pedestals=False)
        c.line([(43, 5), (43, 35)], CARD_BORDER, 0.8)
        c.rect(48, 12, 74, 16, WHITE, NAVY, 1.2)
        c.rect(52, 16, 58, 29, STEEL_ACCENT, NAVY, 1.2)
        c.rect(64, 16, 70, 29, STEEL_ACCENT, NAVY, 1.2)
    elif name == "stringer_plate_straight":
        draw_side_flight(c, 12, 33, 5, 11, 5.2, "plate_straight", show_pedestals=False)
    elif name == "stringer_plate_sawtooth":
        draw_side_flight(c, 12, 33, 5, 11, 5.2, "plate_sawtooth", show_pedestals=False)
    c.save(os.path.join(ICON_DIR, name + ".png"))


def make_tread_icon(name):
    c = CadCanvas(80, 40, CARD_BG)
    c.rect(0.5, 0.5, 78.5, 38.5, CARD_BG, CARD_BORDER, 1.0)
    if name == "tread_framed":
        c.rect(10, 7, 70, 33, STEEL_FILL, NAVY, 1.4)
        c.rect(14, 11, 66, 29, WHITE, NAVY, 1.0)
        for xx in (31, 49):
            c.rect(xx - 1.5, 11, xx + 1.5, 29, STEEL_ACCENT, NAVY, 0.8)
    else:
        c.poly(
            [(12, 10), (68, 10), (68, 30), (63, 30), (63, 15), (17, 15), (17, 30), (12, 30)],
            STEEL_ACCENT,
            NAVY,
            1.3,
        )
    c.save(os.path.join(ICON_DIR, name + ".png"))


def make_plate_end_icon(name):
    c = CadCanvas(80, 40, CARD_BG)
    c.rect(0.5, 0.5, 78.5, 38.5, CARD_BG, CARD_BORDER, 1.0)
    if name == "pl_start_floor":
        c.hatched_slab(6, 31, 74, 37)
        c.poly([(18, 31), (42, 31), (72, 12), (56, 5), (18, 22)], STEEL_FILL, NAVY, 1.3)
        c.line([(18, 22), (18, 31)], DIM, 1.6)
        c.line([(18, 31), (42, 31)], DIM, 1.6)
    elif name == "pl_start_square":
        c.poly([(22, 33), (72, 12), (62, 5), (12, 26)], STEEL_FILL, NAVY, 1.3)
        c.line([(12, 26), (22, 33)], DIM, 1.8)
    elif name == "pl_start_foot":
        c.hatched_slab(6, 31, 74, 37)
        c.poly([(10, 31), (44, 31), (72, 12), (58, 5), (26, 21), (10, 21)], STEEL_FILL, NAVY, 1.3)
        c.line([(10, 31), (26, 31)], DIM, 1.8)
    elif name == "pl_start_apron":
        c.hatched_slab(22, 24, 74, 30)
        c.poly([(18, 35), (34, 35), (72, 12), (58, 5), (18, 22)], STEEL_FILL, NAVY, 1.3)
        c.line([(18, 22), (18, 35)], DIM, 1.8)
    elif name == "pl_end_plumb":
        c.hatched_slab(58, 8, 74, 34)
        c.poly([(8, 28), (58, 28), (58, 10), (26, 10)], STEEL_FILL, NAVY, 1.3)
        c.line([(58, 10), (58, 28)], DIM, 1.8)
    elif name == "pl_end_square":
        c.poly([(8, 29), (56, 11), (66, 19), (18, 35)], STEEL_FILL, NAVY, 1.3)
        c.line([(56, 11), (66, 19)], DIM, 1.8)
    elif name == "pl_end_stub":
        c.hatched_slab(46, 24, 74, 32)
        c.poly([(8, 34), (42, 24), (70, 24), (70, 10), (34, 10), (8, 22)], STEEL_FILL, NAVY, 1.3)
        c.line([(42, 24), (70, 24)], DIM, 1.8)
    elif name == "pl_end_notch":
        c.hatched_slab(46, 20, 74, 34)
        c.poly([(8, 34), (46, 28), (46, 20), (70, 20), (70, 10), (36, 10), (8, 22)], STEEL_FILL, NAVY, 1.3)
        c.line([(46, 20), (70, 20)], DIM, 1.8)
        c.line([(46, 20), (46, 28)], DIM, 1.6)
    elif name == "pl_start_bevel":
        c.hatched_slab(6, 31, 74, 37)
        c.poly([(14, 31), (42, 31), (72, 12), (58, 5), (26, 22), (14, 22)], STEEL_FILL, NAVY, 1.3)
        c.line([(14, 22), (26, 22)], DIM, 1.8)
    elif name == "pl_start_notch":
        c.hatched_slab(6, 24, 34, 36)
        c.poly([(24, 34), (36, 34), (36, 24), (48, 24), (72, 10), (58, 4), (24, 20)], STEEL_FILL, NAVY, 1.3)
        c.line([(24, 34), (36, 34), (36, 24)], DIM, 1.8)
    elif name == "pl_end_droptab":
        c.hatched_slab(54, 14, 74, 36)
        c.poly([(8, 30), (44, 18), (44, 34), (54, 34), (54, 10), (32, 10), (8, 20)], STEEL_FILL, NAVY, 1.3)
        c.line([(44, 18), (44, 34), (54, 34)], DIM, 1.8)
    elif name == "pl_end_flush":
        c.hatched_slab(58, 12, 74, 34)
        c.poly([(8, 32), (58, 26), (58, 12), (34, 12), (8, 22)], STEEL_FILL, NAVY, 1.3)
        c.line([(34, 12), (58, 12)], DIM, 1.8)
    c.save(os.path.join(ICON_DIR, name + ".png"))


def make_railing_icon(name):
    c = CadCanvas(80, 40, CARD_BG)
    c.rect(0.5, 0.5, 78.5, 38.5, CARD_BG, CARD_BORDER, 1.0)
    if name == "rl_mount_auto":
        c.poly([(10, 32), (70, 14), (70, 22), (10, 38)], STEEL_FILL, NAVY, 1.2)
        c.line([(26, 26), (26, 8)], STEEL_ACCENT, 2.2)
        c.line([(54, 18), (54, 4)], STEEL_ACCENT, 2.2)
        c.line([(16, 12), (66, 4)], NAVY, 1.6)
    elif name == "rl_mount_topweld":
        c.poly([(10, 34), (70, 20), (70, 30), (10, 38)], STEEL_FILL, NAVY, 1.2)
        c.rect(36, 6, 44, 26, STEEL_ACCENT, NAVY, 1.2)
        c.poly([(32, 27), (36, 23), (36, 27)], DIM, DIM, 0.8)
        c.poly([(48, 25), (44, 21), (44, 25)], DIM, DIM, 0.8)
    elif name == "rl_mount_topbp":
        c.rect(12, 28, 68, 36, STEEL_FILL, NAVY, 1.2)
        c.rect(24, 23, 56, 28, STEEL_ACCENT, NAVY, 1.2)
        c.rect(36, 5, 44, 23, STEEL_FILL, NAVY, 1.2)
        c.line([(29, 21), (29, 31)], DIM, 1.4)
        c.line([(51, 21), (51, 31)], DIM, 1.4)
    elif name == "rl_mount_sideplt":
        c.rect(18, 12, 34, 34, STEEL_FILL, NAVY, 1.2)
        c.rect(34, 15, 40, 31, STEEL_ACCENT, NAVY, 1.2)
        c.rect(40, 5, 48, 31, LANDING_FILL, NAVY, 1.2)
        c.line([(28, 19), (44, 19)], DIM, 1.4)
        c.line([(28, 27), (44, 27)], DIM, 1.4)
    elif name == "rl_mount_standoff":
        c.rect(14, 12, 28, 34, STEEL_FILL, NAVY, 1.2)
        c.rect(28, 16, 33, 30, STEEL_ACCENT, NAVY, 1.2)
        c.rect(33, 20, 48, 26, STEEL_MID, NAVY, 1.1)
        c.rect(48, 5, 56, 32, LANDING_FILL, NAVY, 1.2)
        c.line([(22, 23), (36, 23)], DIM, 1.4)
    elif name == "rl_mount_treadside":
        c.rect(10, 14, 42, 22, STEEL_FILL, NAVY, 1.2)
        c.rect(42, 12, 47, 26, STEEL_ACCENT, NAVY, 1.2)
        c.rect(47, 4, 55, 28, LANDING_FILL, NAVY, 1.2)
        c.line([(36, 18), (52, 18)], DIM, 1.4)
    elif name == "rl_mount_angle":
        c.rect(14, 10, 30, 34, STEEL_FILL, NAVY, 1.2)
        c.poly([(30, 14), (36, 14), (36, 28), (50, 28), (50, 34), (30, 34)], STEEL_ACCENT, NAVY, 1.2)
        c.rect(42, 4, 50, 28, LANDING_FILL, NAVY, 1.2)
        c.line([(24, 22), (40, 22)], DIM, 1.4)
    c.save(os.path.join(ICON_DIR, name + ".png"))


# ============================================================
# 2. TRANSPARAN, BASLIKSIZ CAD SEMALARI (450x260 px, EN + TR)
# ============================================================
TEXTS = {
    "en": {
        "plan_up": "PLAN — UP",
        "n_risers": "N = Risers",
        "landing": "LANDING",
        "f1": "Flight 1 (N1)",
        "f2": "Flight 2 (N2)",
        "rl_note": "Right / Left\nturn selectable",
        "winder_hdr": "WINDER STAIR",
        "w3": "• 3 Steps: 3 × 30°",
        "w4": "• 4 Steps: 4 × 22.5°",
        "w_box": "Corner: W × W",
        "mid_land": "MID\nLANDING",
        "flight_len": "Flight (N1 × G)",
        "elev": "SIDE ELEVATION",
        "sec": "CROSS-SECTION",
        "mono_cap": "Central Spine (Y = 0)",
        "dual_cap": "SECTION (e = inset from edge)",
        "pl_str_h": "STRAIGHT SIDE PLATE",
        "pl_str_1": "• Exact perpendicular depth: H",
        "pl_str_2": "• Top overhang: ht  |  Thk: t",
        "pl_saw_h": "SAWTOOTH SIDE PLATE",
        "pl_saw_1": "• Top profile follows steps",
        "pl_saw_2": "• Throat depth: Hw  |  Thk: t",
        "w_label": "W (Clear Stair Width)",
        "stiff_cap": "n equally spaced infill stiffeners",
        "nosing": "b (Nosing)",
        "going": "G (Going)",
        "frame_cap": "Perimeter frame\n(Butt / 45° Miter)",
        "cover_cap": "Optional deck plate (t, gap)",
        "ubent_t": "t = Sheet thickness",
        "ubent_note": "Front & rear return lips (hf / hb)",
        "seat_cap": "Gusset Seat Plate (t, 45° chamfer)",
        "land_plan": "LANDING PERIMETER FRAME",
        "land_stiff": "Infill Stiffeners (Y / X)",
        "land_cov": "Deck Plate (t, gap)",
        "land_top": "Mid (Ls) & Top (L_top)",
        "ends_hdr_b": "BOTTOM END STYLES",
        "ends_hdr_t": "TOP END STYLES",
        "ends_bp": "Base Plate (t, W × L)",
        "ends_col": "Support Column (ΔZ)",
        "pb_grid": "BOLT GRID & HOLE DELETION",
        "pb_del": "Delete #2 (1-based)",
        "pb_col": "COLUMN BASE PLATE",
        "pb_ang": "END PLATE / CLIP ANGLE (L)",
        "rl_hdr": "HANDRAIL & GUARDRAIL",
        "rl_infill": "Knee Rails / Balusters (<=115 mm)",
        "rl_kick": "Kickplate (100 mm, gap 10 mm)",
        "rl_conn_h": "STANCHION CONNECTIONS",
        "rl_top_m": "Top Weld / Base Plate",
        "rl_side_m": "Side Bolted Plate / Standoff",
        "rl2_hdr": "RAILING LAYOUT, TRANSITION & END RETURNS",
        "rl2_goose": "Gooseneck / Slope Intersect",
        "rl2_loop": "Closed U-Loop / Wall Return",
        "rlp_hdr": "POST STYLES & REAL STRINGER CONNECTIONS",
        "rlp_twin": "Single / Twin Flat-Bar (2xPL)",
        "rlp_bolt": "Pierces Stringer + Plate",
        "rli_hdr": "RAIL JOIN STYLES & INFILL SYSTEMS",
        "rli_join": "Butt Between / Face-Mount / Grab",
        "rli_inf": "Pickets / Mesh Cassette / Glass",
    },
    "tr": {
        "plan_up": "PLAN — ÇIKIŞ",
        "n_risers": "N = Rıht sayısı",
        "landing": "SAHANLIK",
        "f1": "1. Kol (N1)",
        "f2": "2. Kol (N2)",
        "rl_note": "Sağ / Sol\ndönüş seçilebilir",
        "winder_hdr": "YELPAZE BASAMAK",
        "w3": "• 3 Basamak: 3 × 30°",
        "w4": "• 4 Basamak: 4 × 22.5°",
        "w_box": "Köşe alanı: W × W",
        "mid_land": "ARA\nSAHANLIK",
        "flight_len": "Kol Boyu (N1 × G)",
        "elev": "YAN GÖRÜNÜŞ",
        "sec": "ENKESİT",
        "mono_cap": "Merkezi Tek Omurga (Y = 0)",
        "dual_cap": "ENKESİT (e = kenardan içeri)",
        "pl_str_h": "DÜZ YAN LİMON SACI",
        "pl_str_1": "• Net dik sac genişliği: H",
        "pl_str_2": "• Üst taşma: ht  |  Kalınlık: t",
        "pl_saw_h": "TESTERE DİŞLİ LİMON SACI",
        "pl_saw_1": "• Üst kenar basamakları izler",
        "pl_saw_2": "• Bel yüksekliği: Hw  |  Kalınlık: t",
        "w_label": "W (Merdiven Genişliği)",
        "stiff_cap": "n adet eşit aralıklı ara kayıt",
        "nosing": "b (Burun)",
        "going": "G (Basma)",
        "frame_cap": "Çevre çerçevesi\n(Küt / 45° Gönye)",
        "cover_cap": "Opsiyonel kaplama sacı (t, boşluk)",
        "ubent_t": "t = Sac kalınlığı",
        "ubent_note": "Ön ve arka büküm yüksekliği (hf / hb)",
        "seat_cap": "Bayrak / Oturma Sacı (t, 45° pah)",
        "land_plan": "SAHANLIK ÇEVRE ÇERÇEVESİ",
        "land_stiff": "Ara Kayıtlar (Y / X)",
        "land_cov": "Kaplama Sacı (t, boşluk)",
        "land_top": "Ara (Ls) ve Üst (L_üst)",
        "ends_hdr_b": "ALT UÇ BİRLEŞİM STİLLERİ",
        "ends_hdr_t": "ÜST UÇ BİRLEŞİM STİLLERİ",
        "ends_bp": "Taban Plakası (t, W × L)",
        "ends_col": "Taşıyıcı Kolon (ΔZ)",
        "pb_grid": "CIVATA DİZİLİMİ & DELİK İPTALİ",
        "pb_del": "2. delik iptal (1-tabanlı)",
        "pb_col": "KOLON TABAN PLAKASI",
        "pb_ang": "ALIN PLAKASI / KÖŞEBENT (L)",
        "rl_hdr": "KÜPEŞTE & KORKULUK SİSTEMİ",
        "rl_infill": "Ara Kayıt / Dikey Parmaklık (<=115 mm)",
        "rl_kick": "Tekmelik (100 mm, boşluk 10 mm)",
        "rl_conn_h": "DİKME BAĞLANTI DETAYLARI",
        "rl_top_m": "Üstten Kaynak / Taban Plakalı",
        "rl_side_m": "Yandan Cıvatalı Plaka / Ara Takoz",
        "rl2_hdr": "KORKULUK GEOMETRİSİ, GEÇİŞ & UÇ DÖNÜŞLERİ",
        "rl2_goose": "Deveboynu / Eğim Kesişimi",
        "rl2_loop": "Kapalı U-Dönüş / Duvar",
        "rlp_hdr": "DİKME TİPLERİ & GERÇEK LİMON BAĞLANTILARI",
        "rlp_twin": "Tekli / Çift Lama (2xPL)",
        "rlp_bolt": "Limon + Plaka Birlikte Delikli",
        "rli_hdr": "KAYIT BİRLEŞİMİ & DOLGU SİSTEMLERİ",
        "rli_join": "Dikme Arası / Yüzeye / Tutunma",
        "rli_inf": "Parmaklık / Hasır Kaset / Cam",
    },
}


def sch_geo_straight(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)

    c.hatched_slab(28, 134, 114, 148)
    c.hatched_slab(316, 32, 422, 46)
    c.level_mark(48, 134, "Z1", right=True)
    c.level_mark(374, 32, "Z2", right=True)

    draw_side_flight(c, 112, 134, 7, 29, 14.5, "mono", show_pedestals=True)

    c.dim_v(86, 32, 134, "H", ext_x=112, label_dx=-16)
    c.dim_v(342, 47, 61.5, "h = H/N", ext_x=315, label_dx=34, size=9.5)
    c.dim_h(112, 315, 160, "L = (N-1) × G", ext_y=134, label_dy=-9, size=9.5)

    px0, py0, px1, py1 = 112, 186, 315, 228
    c.rect(px0, py0, px1, py1, STEEL_FILL, NAVY, 1.4)
    for i in range(1, 7):
        xx = px0 + i * 29
        c.line([(xx, py0), (xx, py1)], STEEL_MID, 0.9)
    c.walk_arrow([(px0 + 10, (py0 + py1) / 2), (px1 - 10, (py0 + py1) / 2)], WALK, 1.8, 6.0)
    c.text(213, 175, tx["plan_up"], size=9.2, color=WALK, bold=True)
    c.dim_v(86, py0, py1, "W", ext_x=px0, label_dx=-16)
    c.dim_h(px0, px0 + 29, 241, "G", ext_y=py1, label_dy=10, size=9.5)
    c.text(382, 207, tx["n_risers"], size=9.5, color=MUTED, bold=True)

    c.save(os.path.join(SCH_DIR, f"schematic_geo_straight_{lang}.png"))


def sch_geo_straight_landing(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)
    f1x0, f1x1 = 40, 170
    lx0, lx1 = 170, 250
    f2x0, f2x1 = 250, 410
    py0, py1 = 170, 220
    c.rect(f1x0, py0, f1x1, py1, STEEL_FILL, NAVY, 1.4)
    c.rect(lx0, py0, lx1, py1, LANDING_FILL, NAVY, 1.5)
    c.rect(f2x0, py0, f2x1, py1, STEEL_FILL, NAVY, 1.4)
    for i in range(1, 5):
        c.line([(f1x0 + i * 26, py0), (f1x0 + i * 26, py1)], STEEL_MID, 0.9)
    for i in range(1, 6):
        c.line([(f2x0 + i * 26.6, py0), (f2x0 + i * 26.6, py1)], STEEL_MID, 0.9)
    c.text((lx0 + lx1) / 2, (py0 + py1) / 2, tx["landing"], size=8.5, color=STEEL_DARK, bold=True)
    c.walk_arrow([(52, 195), (398, 195)], WALK, 1.9, 6.5)
    c.dim_v(24, py0, py1, "W", ext_x=f1x0, label_dx=-12)
    c.dim_h(f1x0, f1x1, 238, tx["f1"], ext_y=py1, label_dy=11, size=9.5)
    c.dim_h(lx0, lx1, 238, "Ls", ext_y=py1, label_dy=11, size=9.5)
    c.dim_h(f2x0, f2x1, 238, tx["f2"], ext_y=py1, label_dy=11, size=9.5)
    # Yan gorunus
    z0 = 130
    c.hatched_slab(14, z0, 60, z0 + 12)
    c.line([(60, z0), (170, z0 - 50), (250, z0 - 50), (400, z0 - 100)], NAVY, 1.6)
    c.dashed_line(60, z0, 400, z0, CARD_BORDER, 1.0, 5, 4)
    c.dim_v(430, z0 - 100, z0, "H", ext_x=400, label_dx=-12)
    c.text(225, 24, tx["elev"], size=9.5, color=MUTED, bold=True)
    c.save(os.path.join(SCH_DIR, f"schematic_geo_straight_landing_{lang}.png"))


def sch_geo_90_landing(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)

    f1x0, f1y0, f1x1, f1y1 = 52, 152, 220, 214
    lx0, ly0, lx1, ly1 = 220, 152, 290, 214
    f2x0, f2y0, f2x1, f2y1 = 220, 34, 290, 152

    c.rect(f1x0, f1y0, f1x1, f1y1, STEEL_FILL, NAVY, 1.4)
    for i in range(1, 7):
        c.line([(f1x0 + i * 24, f1y0), (f1x0 + i * 24, f1y1)], STEEL_MID, 0.9)
    c.rect(lx0, ly0, lx1, ly1, LANDING_FILL, NAVY, 1.5)
    c.text((lx0 + lx1) / 2, (ly0 + ly1) / 2 + 16, tx["landing"], size=8.5, color=STEEL_DARK, bold=True)
    c.rect(f2x0, f2y0, f2x1, f2y1, STEEL_FILL, NAVY, 1.4)
    for i in range(1, 5):
        c.line([(f2x0, f2y0 + i * 23.6), (f2x1, f2y0 + i * 23.6)], STEEL_MID, 0.9)

    c.walk_arrow([(66, 183), (255, 183), (255, 48)], WALK, 1.9, 6.5)

    c.dim_v(32, f1y0, f1y1, "W", ext_x=f1x0, label_dx=-14)
    c.dim_h(f1x0, f1x1, 236, tx["f1"], ext_y=f1y1, label_dy=11, size=9.5)
    c.dim_h(lx0, lx1, 236, "Ls", ext_y=ly1, label_dy=11, size=9.5)
    c.dim_h(f2x0, f2x1, 18, "W", ext_y=f2y0, label_dy=-9, size=9.5)
    c.dim_v(316, f2y0, f2y1, tx["f2"], ext_x=f2x1, label_dx=40, size=9.5)
    c.text(382, 186, tx["rl_note"], size=9.5, color=MUTED, bold=True)

    c.save(os.path.join(SCH_DIR, f"schematic_geo_90_landing_{lang}.png"))


def sch_geo_90_winder(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)

    f1x0, f1y0, f1x1, f1y1 = 48, 146, 192, 214
    wx0, wy0, wx1, wy1 = 192, 146, 260, 214
    f2x0, f2y0, f2x1, f2y1 = 192, 34, 260, 146

    c.rect(f1x0, f1y0, f1x1, f1y1, STEEL_FILL, NAVY, 1.4)
    for i in range(1, 6):
        c.line([(f1x0 + i * 24, f1y0), (f1x0 + i * 24, f1y1)], STEEL_MID, 0.9)

    c.rect(wx0, wy0, wx1, wy1, LANDING_FILL, NAVY, 1.5)
    cx, cy = wx0, wy0
    for k in range(1, 3):
        ang = math.radians(90.0 * k / 3.0)
        ex, ey = clip_ray_to_square(cx, cy, ang, wx0, wy0, wx1, wy1)
        c.line([(cx, cy), (ex, ey)], NAVY, 1.3)

    c.rect(f2x0, f2y0, f2x1, f2y1, STEEL_FILL, NAVY, 1.4)
    for i in range(1, 5):
        c.line([(f2x0, f2y0 + i * 22.4), (f2x1, f2y0 + i * 22.4)], STEEL_MID, 0.9)

    c.walk_arrow([(62, 180), (216, 180), (226, 170), (226, 48)], WALK, 1.9, 6.5)

    c.dim_v(30, f1y0, f1y1, "W", ext_x=f1x0, label_dx=-14)
    c.dim_h(wx0, wx1, 236, "W", ext_y=wy1, label_dy=11, size=9.5)

    c.rect(294, 48, 438, 166, (255, 255, 255, 190), CARD_BORDER, 1.1)
    c.text(366, 66, tx["winder_hdr"], size=9.5, color=NAVY, bold=True)
    c.line([(306, 78), (426, 78)], CARD_BORDER, 0.8)
    c.text(366, 98, tx["w3"], size=9.5, color=DIM, bold=True)
    c.text(366, 120, tx["w4"], size=9.5, color=DIM, bold=True)
    c.text(366, 146, tx["w_box"], size=9.0, color=MUTED)

    c.save(os.path.join(SCH_DIR, f"schematic_geo_90_winder_{lang}.png"))


def sch_geo_180_landing(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)

    f1x0, f1y0, f1x1, f1y1 = 64, 34, 244, 96
    f2x0, f2y0, f2x1, f2y1 = 64, 136, 244, 198
    lx0, ly0, lx1, ly1 = 244, 34, 330, 198

    c.rect(f1x0, f1y0, f1x1, f1y1, STEEL_FILL, NAVY, 1.4)
    c.rect(f2x0, f2y0, f2x1, f2y1, STEEL_FILL, NAVY, 1.4)
    for i in range(1, 7):
        xx = f1x0 + i * 25.7
        c.line([(xx, f1y0), (xx, f1y1)], STEEL_MID, 0.9)
        c.line([(xx, f2y0), (xx, f2y1)], STEEL_MID, 0.9)

    c.rect(lx0, ly0, lx1, ly1, LANDING_FILL, NAVY, 1.5)
    c.text((lx0 + lx1) / 2, (ly0 + ly1) / 2, tx["mid_land"], size=9.5, color=STEEL_DARK, bold=True)
    c.walk_arrow([(80, 65), (287, 65), (287, 167), (80, 167)], WALK, 1.9, 6.5)

    c.dim_v(40, f1y0, f1y1, "W", ext_x=f1x0, label_dx=-14)
    c.dim_v(40, f1y1, f2y0, "Gap", ext_x=f1x0, label_dx=-16, size=9.5)
    c.dim_v(40, f2y0, f2y1, "W", ext_x=f2x0, label_dx=-14)
    c.dim_h(f1x0, f1x1, 224, tx["flight_len"], ext_y=f2y1, label_dy=12, size=9.5)
    c.dim_h(lx0, lx1, 224, "Ls", ext_y=ly1, label_dy=12, size=9.5)
    c.dim_v(360, ly0, ly1, "2W + Gap", ext_x=lx1, label_dx=34, size=9.5)

    c.save(os.path.join(SCH_DIR, f"schematic_geo_180_landing_{lang}.png"))


def sch_stringer_monocoque(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)

    c.hatched_slab(14, 200, 68, 214)
    draw_side_flight(c, 54, 200, 6, 30, 20, "mono", show_pedestals=True)
    c.text(142, 234, tx["elev"], size=9.5, color=MUTED, bold=True)

    c.dashed_line(270, 16, 270, 246, CARD_BORDER, 1.0, 5, 4)

    cx, ty = 362, 102
    c.rect(cx - 64, ty, cx + 64, ty + 14, STEEL_FILL, NAVY, 1.5)
    c.rect(cx - 18, ty + 14, cx + 18, ty + 68, STEEL_ACCENT, NAVY, 1.6)
    c.rect(cx - 12, ty + 20, cx + 12, ty + 62, WHITE, NAVY, 1.1)
    c.dashed_line(cx, ty - 14, cx, ty + 84, WALK, 1.0, 6, 3)

    c.dim_h(cx - 64, cx + 64, ty - 22, "W", ext_y=ty, label_dy=-10)
    c.text(cx, ty + 96, tx["mono_cap"], size=9.5, color=DIM, bold=True)
    c.text(cx, 234, tx["sec"], size=9.5, color=MUTED, bold=True)

    c.save(os.path.join(SCH_DIR, f"schematic_stringer_monocoque_{lang}.png"))


def sch_stringer_dualcoque(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)

    c.hatched_slab(14, 200, 68, 214)
    draw_side_flight(c, 54, 200, 6, 30, 20, "dual", show_pedestals=True)
    c.text(142, 234, tx["elev"], size=9.5, color=MUTED, bold=True)

    c.dashed_line(266, 16, 266, 246, CARD_BORDER, 1.0, 5, 4)

    cx, ty = 360, 100
    xL, xR = cx - 68, cx + 68
    c.rect(xL, ty, xR, ty + 14, STEEL_FILL, NAVY, 1.5)
    for bx in (xL + 22, xR - 22):
        c.rect(bx - 12, ty + 14, bx + 12, ty + 62, STEEL_ACCENT, NAVY, 1.5)
        c.rect(bx - 7, ty + 19, bx + 7, ty + 57, WHITE, NAVY, 1.0)
        c.dashed_line(bx, ty - 6, bx, ty + 74, WALK, 0.9, 5, 3)

    c.dim_h(xL, xR, ty - 22, "W", ext_y=ty, label_dy=-10)
    c.dim_h(xL, xL + 22, ty + 84, "e", ext_y=ty + 14, label_dy=11, size=10)
    c.dim_h(xR - 22, xR, ty + 84, "e", ext_y=ty + 14, label_dy=11, size=10)
    c.text(cx, 224, tx["dual_cap"], size=9.2, color=MUTED, bold=True)
    c.text(cx, 242, tx["seat_cap"], size=8.8, color=DIM, bold=True)

    c.save(os.path.join(SCH_DIR, f"schematic_stringer_dualcoque_{lang}.png"))


def sch_stringer_plate(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)

    # Top half: Straight side plate with H (full perpendicular depth) and ht (top overhang above nosing)
    draw_side_flight(c, 48, 108, 5, 32, 16, "plate_straight", show_pedestals=False)
    # Nosing line dashed + perpendicular dimension indicators H and ht
    c.dashed_line(42, 95, 206, 13, WALK, 0.9, 4, 3)
    c.line([(146, 51), (156, 71)], DIM, 1.4)
    c.text(167, 75, "H", size=9.5, color=DIM, bold=True)
    c.line([(86, 65), (90, 73)], DIM, 1.4)
    c.text(75, 57, "ht", size=9.2, color=DIM, bold=True)

    c.text(254, 42, tx["pl_str_h"], size=10, color=NAVY, bold=True, anchor="lm")
    c.text(254, 62, tx["pl_str_1"], size=9, color=MUTED, anchor="lm")
    c.text(254, 80, tx["pl_str_2"], size=9, color=DIM, bold=True, anchor="lm")

    c.dashed_line(14, 130, 436, 130, CARD_BORDER, 1.0, 5, 4)

    # Bottom half: Sawtooth side plate with Hw (throat depth)
    draw_side_flight(c, 48, 240, 5, 32, 16, "plate_sawtooth", show_pedestals=False)
    c.line([(128, 198), (136, 214)], DIM, 1.3)
    c.text(148, 216, "Hw", size=9.2, color=DIM, bold=True)
    c.text(254, 166, tx["pl_saw_h"], size=10, color=NAVY, bold=True, anchor="lm")
    c.text(254, 186, tx["pl_saw_1"], size=9, color=MUTED, anchor="lm")
    c.text(254, 204, tx["pl_saw_2"], size=9, color=DIM, bold=True, anchor="lm")

    c.rect(284, 224, 292, 250, STEEL_ACCENT, NAVY, 1.2)
    c.rect(292, 228, 378, 236, STEEL_FILL, NAVY, 1.1)
    c.rect(378, 224, 386, 250, STEEL_ACCENT, NAVY, 1.2)
    c.text(274, 237, "t", size=9.5, color=DIM, bold=True)

    c.save(os.path.join(SCH_DIR, f"schematic_stringer_plate_{lang}.png"))


def sch_ends_columns(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)

    # Top-left: Bottom end styles (Floor foot + Base Plate)
    c.text(112, 12, tx["ends_hdr_b"], size=9.2, color=NAVY, bold=True)
    c.hatched_slab(16, 102, 206, 114)
    c.poly([(36, 94), (104, 94), (186, 44), (166, 28), (74, 72), (36, 72)], STEEL_FILL, NAVY, 1.4)
    # Base plate under floor foot
    c.rect(28, 94, 112, 102, STEEL_ACCENT, NAVY, 1.3)
    c.dim_h(36, 74, 58, "Lb", ext_y=72, label_dy=-9, size=9.2)
    c.text(112, 126, tx["ends_bp"], size=8.8, color=DIM, bold=True)

    c.dashed_line(224, 10, 224, 250, CARD_BORDER, 1.0, 5, 4)

    # Top-right: Top end style (Seated L-Notch + Horizontal Stub)
    c.text(338, 12, tx["ends_hdr_t"], size=9.2, color=NAVY, bold=True)
    c.hatched_slab(342, 82, 434, 120)
    c.poly([(242, 120), (342, 98), (342, 82), (416, 82), (416, 52), (324, 52), (242, 84)], STEEL_FILL, NAVY, 1.4)
    c.dim_h(342, 416, 36, "Lt", ext_y=52, label_dy=-9, size=9.2)
    c.dim_v(430, 52, 82, "hn", ext_x=416, label_dx=10, size=9.2)

    # Bottom row: Support column under landing with base plate and ΔZ
    c.dashed_line(16, 144, 434, 144, CARD_BORDER, 1.0, 5, 4)
    c.rect(246, 166, 418, 178, LANDING_FILL, NAVY, 1.4)
    c.rect(384, 178, 400, 234, STEEL_ACCENT, NAVY, 1.4)
    c.rect(372, 234, 412, 240, STEEL_DARK, NAVY, 1.2)
    c.hatched_slab(246, 240, 424, 252)
    c.dim_v(364, 178, 240, "ΔZ", ext_x=384, label_dx=-14, size=9.2)
    c.text(294, 206, tx["ends_col"], size=8.8, color=NAVY, bold=True)

    # Bottom-left: Quick note for slab drop apron
    c.hatched_slab(52, 184, 198, 202)
    c.poly([(46, 232), (82, 232), (186, 170), (168, 156), (46, 184)], STEEL_FILL, NAVY, 1.3)
    c.dim_v(32, 184, 232, "Lb", ext_x=46, label_dx=-14, size=9.2)

    c.save(os.path.join(SCH_DIR, f"schematic_ends_columns_{lang}.png"))


def sch_tread_framed(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)

    x0, y0, x1, y1 = 80, 32, 372, 122
    fw = 12
    c.rect(x0, y0, x1, y1, STEEL_FILL, NAVY, 1.6)
    c.rect(x0 + fw, y0 + fw, x1 - fw, y1 - fw, WHITE, NAVY, 1.2)
    # 45 deg miter corner lines
    c.line([(x0, y0), (x0 + fw, y0 + fw)], DIM, 1.1)
    c.line([(x1, y0), (x1 - fw, y0 + fw)], DIM, 1.1)
    c.line([(x1, y1), (x1 - fw, y1 - fw)], DIM, 1.1)
    c.line([(x0, y1), (x0 + fw, y1 - fw)], DIM, 1.1)
    for k in (1, 2):
        xx = x0 + (x1 - x0) * k / 3.0
        c.rect(xx - 4, y0 + fw, xx + 4, y1 - fw, STEEL_ACCENT, NAVY, 1.1)

    c.dim_h(x0, x1, 16, tx["w_label"], ext_y=y0, label_dy=-9, size=9.5)
    c.dim_v(54, y0, y1, "D = G + b", ext_x=x0, label_dx=-26, size=9.5)
    c.text(226, 138, tx["stiff_cap"], size=9.5, color=DIM, bold=True)

    c.dashed_line(20, 154, 430, 154, CARD_BORDER, 1.0, 5, 4)
    sx0, sy0 = 104, 186
    c.rect(sx0 - 50, sy0 + 28, sx0 + 32, sy0 + 46, SLAB_FILL, CARD_BORDER, 1.0)
    # Optional top cover plate (inset by gap)
    c.rect(sx0 + 6, sy0 - 6, sx0 + 174, sy0, LANDING_FILL, DIM, 1.1)
    c.rect(sx0, sy0, sx0 + 180, sy0 + 20, STEEL_FILL, NAVY, 1.5)
    c.rect(sx0 + 14, sy0 + 4, sx0 + 166, sy0 + 16, WHITE, NAVY, 1.0)
    c.text(194, sy0 - 15, tx["cover_cap"], size=8.6, color=DIM, bold=True)
    c.dim_h(sx0, sx0 + 32, 238, tx["nosing"], ext_y=sy0 + 20, label_dy=10, size=9.5)
    c.dim_h(sx0 + 32, sx0 + 180, 238, tx["going"], ext_y=sy0 + 20, label_dy=10, size=9.5)
    c.text(358, 196, tx["frame_cap"], size=9.2, color=MUTED, bold=True)

    c.save(os.path.join(SCH_DIR, f"schematic_tread_framed_{lang}.png"))


def sch_tread_ubent(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)

    x0, y0, x1, y1 = 100, 58, 350, 148
    t = 12
    pts = [
        (x0, y1), (x0, y0), (x1, y0), (x1, y1),
        (x1 - t, y1), (x1 - t, y0 + t), (x0 + t, y0 + t), (x0 + t, y1),
    ]
    c.poly(pts, STEEL_ACCENT, NAVY, 1.6)
    c.dim_h(x0, x1, 36, "D = G + b", ext_y=y0, label_dy=-10, size=10)
    c.dim_v(74, y0, y1, "hf", ext_x=x0, label_dx=-16, size=10)
    c.dim_v(376, y0, y1, "hb", ext_x=x1, label_dx=16, size=10)
    c.text(225, 114, tx["ubent_t"], size=9.5, color=DIM, bold=True)
    c.text(225, 196, tx["ubent_note"], size=9.5, color=MUTED, bold=True)

    c.save(os.path.join(SCH_DIR, f"schematic_tread_ubent_{lang}.png"))


def sch_landing(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)

    # Plan view of landing outer-boundary frame + stiffeners + optional cover plate
    x0, y0, x1, y1 = 62, 36, 262, 160
    fw = 13
    c.rect(x0, y0, x1, y1, STEEL_FILL, NAVY, 1.6)
    c.rect(x0 + fw, y0 + fw, x1 - fw, y1 - fw, WHITE, NAVY, 1.2)
    # 45 deg corner miter indicators
    c.line([(x0, y0), (x0 + fw, y0 + fw)], DIM, 1.1)
    c.line([(x1, y0), (x1 - fw, y0 + fw)], DIM, 1.1)
    c.line([(x1, y1), (x1 - fw, y1 - fw)], DIM, 1.1)
    c.line([(x0, y1), (x0 + fw, y1 - fw)], DIM, 1.1)
    # Vertical Y stiffeners
    for k in (1, 2, 3):
        xx = x0 + (x1 - x0) * k / 4.0
        c.rect(xx - 3.5, y0 + fw, xx + 3.5, y1 - fw, STEEL_ACCENT, NAVY, 1.0)
    # Cover plate inset dashed outline
    c.dashed_line(x0 + 6, y0 + 6, x1 - 6, y0 + 6, DIM, 1.0, 5, 3)
    c.dashed_line(x1 - 6, y0 + 6, x1 - 6, y1 - 6, DIM, 1.0, 5, 3)
    c.dashed_line(x1 - 6, y1 - 6, x0 + 6, y1 - 6, DIM, 1.0, 5, 3)
    c.dashed_line(x0 + 6, y1 - 6, x0 + 6, y0 + 6, DIM, 1.0, 5, 3)

    c.dim_h(x0, x1, 18, "Ls / L_top", ext_y=y0, label_dy=-9, size=9.5)
    c.dim_v(36, y0, y1, "W", ext_x=x0, label_dx=-14, size=9.5)
    c.text(162, 178, tx["land_plan"], size=9.2, color=NAVY, bold=True)

    # Side section of landing + cover plate gap on right side
    c.dashed_line(286, 16, 286, 244, CARD_BORDER, 1.0, 5, 4)
    sx0, sy0, sx1 = 304, 88, 434
    c.rect(sx0 + 8, sy0 - 9, sx1 - 8, sy0, LANDING_FILL, DIM, 1.2)
    c.rect(sx0, sy0, sx0 + 18, sy0 + 34, STEEL_FILL, NAVY, 1.4)
    c.rect(sx1 - 18, sy0, sx1, sy0 + 34, STEEL_FILL, NAVY, 1.4)
    c.rect(sx0 + 18, sy0, sx1 - 18, sy0 + 22, STEEL_ACCENT, NAVY, 1.1)
    c.text(369, 64, tx["land_cov"], size=9.0, color=DIM, bold=True)
    c.text(369, 146, tx["land_stiff"], size=9.2, color=NAVY, bold=True)
    c.text(369, 168, tx["land_top"], size=9.0, color=MUTED, bold=True)

    # Bottom mini diagram: Top Landing attached to final step
    draw_side_flight(c, 58, 244, 3, 28, 12, "mono", show_pedestals=False)
    c.rect(142, 208, 232, 217, LANDING_FILL, NAVY, 1.3)
    c.dim_h(142, 232, 236, "L_top", ext_y=217, label_dy=10, size=9.2)

    c.save(os.path.join(SCH_DIR, f"schematic_landing_{lang}.png"))


def sch_plates_bolts(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)

    # Left: Base Plate plan with 4-hole grid (1..4) and deleted hole #2
    c.text(114, 14, tx["pb_grid"], size=9.2, color=NAVY, bold=True)
    x0, y0, x1, y1 = 36, 44, 192, 168
    c.rect(x0, y0, x1, y1, STEEL_FILL, NAVY, 1.5)
    # Center stringer footprint
    c.rect(86, 62, 142, 150, LANDING_FILL, STEEL_DARK, 1.1)
    # 4 bolt holes (1: bottom-left, 2: bottom-right DELETED, 3: top-left, 4: top-right)
    pts = [(62, 142, "1", False), (166, 142, "2", True), (62, 70, "3", False), (166, 70, "4", False)]
    for bx, by, num, deleted in pts:
        if deleted:
            c.circle(bx, by, 7.5, WHITE, DIM, 1.2)
            c.line([(bx - 6, by - 6), (bx + 6, by + 6)], DIM, 1.6)
            c.line([(bx - 6, by + 6), (bx + 6, by - 6)], DIM, 1.6)
            c.text(bx, by - 14, num, size=8.5, color=DIM, bold=True)
        else:
            c.circle(bx, by, 7.5, STEEL_ACCENT, NAVY, 1.2)
            c.circle(bx, by, 3.0, WHITE, NAVY, 0.8)
            c.text(bx, by - 14, num, size=8.5, color=NAVY, bold=True)
    c.dim_h(62, 166, 186, "DistX", ext_y=168, label_dy=11, size=9.2)
    c.dim_v(26, 70, 142, "DistY", ext_x=36, label_dx=-14, size=8.8)
    c.text(114, 224, tx["pb_del"], size=9.0, color=DIM, bold=True)

    c.dashed_line(226, 10, 226, 250, CARD_BORDER, 1.0, 5, 4)

    # Top-right: Column Base Plate elevation
    c.text(338, 14, tx["pb_col"], size=9.2, color=NAVY, bold=True)
    c.hatched_slab(256, 106, 422, 118)
    c.rect(286, 94, 392, 106, STEEL_ACCENT, NAVY, 1.4)
    c.rect(318, 34, 360, 94, STEEL_FILL, NAVY, 1.4)
    c.line([(300, 90), (300, 110)], DIM, 1.4)
    c.line([(378, 90), (378, 110)], DIM, 1.4)
    c.dim_h(286, 392, 130, "W / L", ext_y=106, label_dy=10, size=9.0)

    c.dashed_line(238, 148, 438, 148, CARD_BORDER, 1.0, 5, 4)

    # Bottom-right: End Plate & Clip Angle (L-profile)
    c.text(338, 162, tx["pb_ang"], size=9.2, color=NAVY, bold=True)
    c.hatched_slab(378, 178, 422, 244)
    c.poly([(248, 236), (366, 236), (366, 186), (290, 186)], STEEL_FILL, NAVY, 1.4)
    # End plate
    c.rect(366, 182, 378, 240, STEEL_ACCENT, NAVY, 1.4)
    # Clip angle L
    c.poly([(338, 226), (366, 226), (366, 192), (358, 192), (358, 218), (338, 218)], LANDING_FILL, NAVY, 1.2)
    c.line([(360, 198), (384, 198)], DIM, 1.5)
    c.line([(360, 228), (384, 228)], DIM, 1.5)

    c.save(os.path.join(SCH_DIR, f"schematic_plates_bolts_{lang}.png"))


def sch_railing(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)
    c.text(225, 12, tx["rl_hdr"], size=9.6, color=NAVY, bold=True)

    # Sloped stair flight + horizontal landing with railing
    c.poly([(36, 214), (240, 124), (396, 124), (396, 140), (244, 140), (54, 224)], STEEL_FILL, NAVY, 1.3)
    # Posts (stanchions)
    posts = [(56, 205, 125), (148, 164, 84), (240, 124, 44), (318, 124, 34), (388, 124, 34)]
    for px, py0, py1 in posts:
        c.line([(px, py0), (px, py1)], STEEL_ACCENT, 2.8)
    # Top handrail (with gooseneck transition to higher landing height + extension)
    c.line([(38, 125), (56, 125), (240, 44), (252, 34), (414, 34)], NAVY, 2.4)
    # Mid rails (2 knee rails)
    c.line([(56, 152), (240, 72), (388, 64)], STEEL_MID, 1.5)
    c.line([(56, 178), (240, 98), (388, 94)], STEEL_MID, 1.5)
    # Vertical balusters sample in landing bay
    for bx in (264, 282, 300):
        c.line([(bx, 114), (bx, 36)], WALK, 1.1)
    # Kickplate on landing
    c.rect(240, 108, 388, 120, LANDING_FILL, DIM, 1.1)

    # Dimensions
    c.dim_v(24, 125, 205, "Hf", ext_x=56, label_dx=-10, size=9.2)
    c.dim_v(430, 34, 124, "Hl", ext_x=388, label_dx=10, size=9.2)
    c.dim_h(56, 148, 232, "S_max", ext_y=205, label_dy=11, size=9.0)
    c.text(286, 174, tx["rl_infill"], size=8.8, color=WALK, bold=True)
    c.text(286, 196, tx["rl_kick"], size=8.8, color=DIM, bold=True)

    c.save(os.path.join(SCH_DIR, f"schematic_railing_{lang}.png"))


def sch_railing_conn(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)
    c.text(225, 12, tx["rl_conn_h"], size=9.6, color=NAVY, bold=True)

    # Left: Top-mounted Base Plate on Stringer
    c.text(112, 34, tx["rl_top_m"], size=8.8, color=NAVY, bold=True)
    c.rect(44, 156, 180, 198, STEEL_FILL, NAVY, 1.4)
    c.rect(68, 142, 156, 156, STEEL_ACCENT, NAVY, 1.4)
    c.rect(102, 62, 122, 142, LANDING_FILL, NAVY, 1.4)
    c.line([(82, 134), (82, 166)], DIM, 1.6)
    c.line([(142, 134), (142, 166)], DIM, 1.6)
    c.dim_h(68, 156, 218, "W / L", ext_y=156, label_dy=11, size=9.0)

    c.dashed_line(225, 28, 225, 246, CARD_BORDER, 1.0, 5, 4)

    # Right: Side-mounted Bolted Plate + Standoff Bracket
    c.text(338, 34, tx["rl_side_m"], size=8.8, color=NAVY, bold=True)
    c.rect(256, 114, 292, 220, STEEL_FILL, NAVY, 1.4)
    c.rect(292, 130, 304, 206, STEEL_ACCENT, NAVY, 1.4)
    c.rect(304, 156, 346, 180, STEEL_MID, NAVY, 1.2)
    c.rect(346, 56, 366, 212, LANDING_FILL, NAVY, 1.4)
    c.line([(278, 144), (314, 144)], DIM, 1.6)
    c.line([(278, 192), (314, 192)], DIM, 1.6)
    c.dim_h(292, 356, 94, "e", ext_y=130, label_dy=-10, size=9.5)
    c.dim_v(394, 114, 212, "Drop", ext_x=366, label_dx=16, size=9.0)

    c.save(os.path.join(SCH_DIR, f"schematic_railing_conn_{lang}.png"))


def sch_railing_v2(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)
    c.text(225, 12, tx["rl2_hdr"], size=9.2, color=NAVY, bold=True)

    c.poly([(46, 212), (242, 124), (398, 124), (398, 140), (246, 140), (64, 222)], STEEL_FILL, NAVY, 1.3)
    for px, py0, py1 in [(66, 203, 125), (154, 163, 85), (242, 124, 46), (318, 124, 34), (382, 124, 34)]:
        c.line([(px, py0), (px, py1)], STEEL_ACCENT, 2.6)
    c.line([(66, 178), (36, 178), (36, 125), (66, 125), (242, 46), (242, 34), (416, 34)], (196, 48, 48, 255), 2.2)
    c.line([(66, 154), (242, 74), (382, 68)], STEEL_MID, 1.3)
    c.line([(66, 178), (242, 98), (382, 96)], STEEL_MID, 1.3)

    c.dim_v(20, 125, 203, "Hf", ext_x=66, label_dx=-8, size=8.8)
    c.dim_v(432, 34, 124, "Hl", ext_x=382, label_dx=8, size=8.8)
    c.text(132, 240, tx["rl2_loop"], size=8.5, color=DIM, bold=True)
    c.text(318, 174, tx["rl2_goose"], size=8.5, color=NAVY, bold=True)
    c.save(os.path.join(SCH_DIR, f"schematic_railing_v2_{lang}.png"))


def sch_railing_posts(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)
    c.text(225, 12, tx["rlp_hdr"], size=9.2, color=NAVY, bold=True)

    c.text(110, 32, tx["rlp_twin"], size=8.6, color=NAVY, bold=True)
    c.rect(36, 176, 184, 206, STEEL_FILL, NAVY, 1.3)
    c.rect(62, 162, 158, 176, STEEL_ACCENT, NAVY, 1.3)
    c.rect(56, 156, 164, 162, LANDING_FILL, DIM, 1.0)
    c.rect(86, 56, 98, 156, STEEL_ACCENT, NAVY, 1.3)
    c.rect(122, 56, 134, 156, STEEL_ACCENT, NAVY, 1.3)
    for sy in (78, 108, 138):
        c.rect(98, sy, 122, sy + 8, STEEL_MID, NAVY, 1.0)
    c.dim_h(98, 122, 46, "g", ext_y=56, label_dy=-8, size=8.8)

    c.dashed_line(225, 28, 225, 248, CARD_BORDER, 1.0, 5, 4)

    c.text(338, 32, tx["rlp_bolt"], size=8.6, color=DIM, bold=True)
    c.rect(256, 104, 290, 218, STEEL_FILL, NAVY, 1.4)
    c.rect(290, 120, 302, 202, STEEL_ACCENT, NAVY, 1.4)
    c.rect(302, 146, 344, 166, STEEL_MID, NAVY, 1.1)
    c.rect(344, 52, 364, 208, LANDING_FILL, NAVY, 1.4)
    c.line([(246, 136), (314, 136)], (196, 48, 48, 255), 1.8)
    c.line([(246, 186), (314, 186)], (196, 48, 48, 255), 1.8)
    c.dim_h(290, 354, 86, "e", ext_y=120, label_dy=-9, size=9.0)
    c.dim_v(396, 104, 208, "Drop", ext_x=364, label_dx=16, size=8.8)
    c.save(os.path.join(SCH_DIR, f"schematic_railing_posts_{lang}.png"))


def sch_railing_infill(lang):
    tx = TEXTS[lang]
    c = CadCanvas(450, 260, TRANS)
    c.text(225, 12, tx["rli_hdr"], size=9.2, color=NAVY, bold=True)

    c.text(112, 32, tx["rli_join"], size=8.5, color=NAVY, bold=True)
    c.rect(30, 56, 44, 214, STEEL_ACCENT, NAVY, 1.3)
    c.rect(180, 56, 194, 214, STEEL_ACCENT, NAVY, 1.3)
    c.line([(26, 56), (198, 56)], NAVY, 2.6)
    c.line([(36, 82), (188, 82)], (196, 48, 48, 255), 2.0)
    c.rect(44, 114, 180, 122, STEEL_MID, NAVY, 1.0)
    c.rect(44, 190, 180, 198, STEEL_MID, NAVY, 1.0)
    for bx in (66, 92, 118, 144, 168):
        c.line([(bx, 122), (bx, 190)], WALK, 1.2)

    c.dashed_line(225, 28, 225, 248, CARD_BORDER, 1.0, 5, 4)

    c.text(338, 32, tx["rli_inf"], size=8.5, color=WALK, bold=True)
    c.rect(248, 56, 262, 214, STEEL_ACCENT, NAVY, 1.3)
    c.rect(404, 56, 418, 214, STEEL_ACCENT, NAVY, 1.3)
    c.line([(244, 56), (422, 56)], NAVY, 2.6)
    c.rect(274, 72, 392, 186, (210, 236, 248, 220), WALK, 1.3)
    for cx, cy in [(262, 92), (262, 164), (392, 92), (392, 164)]:
        c.rect(cx, cy - 6, cx + 14, cy + 6, STEEL_DARK, NAVY, 1.0)
    c.rect(262, 194, 404, 210, LANDING_FILL, DIM, 1.1)
    c.save(os.path.join(SCH_DIR, f"schematic_railing_infill_{lang}.png"))


def make_pro_catalog_icon():
    # SteelStairPro (V2) katalog ikonu: saf beyaz arka plan + 3B izometrik celik merdiven + KORKULUK!
    c = CadCanvas(96, 96, WHITE)
    c.poly([(10, 88), (34, 93), (88, 62), (64, 56)], (232, 238, 246, 255), None, 0)

    def iso(u, v, w):
        x = 9.0 + u * 0.78 + v * 0.56
        y = 82.0 - u * 0.30 + v * 0.30 - w * 0.80
        return (x, y)

    # Arka limon saci
    back_str = [iso(0, 0, 0), iso(56, 0, 42), iso(76, 0, 42), iso(76, 0, 31), iso(56, 0, 31), iso(12, 0, 0)]
    c.poly(back_str, (35, 88, 152, 255), (18, 48, 88, 255), 1.0)

    # Arka korkuluk (dikmeler + kupeste)
    for pu, pw in [(4, 3), (30, 22), (56, 42), (74, 42)]:
        c.line([iso(pu, 0, pw), iso(pu, 0, pw + 24)], (64, 118, 178, 255), 1.4)
    c.line([iso(4, 0, 27), iso(56, 0, 66), iso(74, 0, 66)], (26, 72, 130, 255), 1.7)
    c.line([iso(4, 0, 15), iso(56, 0, 54), iso(74, 0, 54)], (96, 144, 196, 255), 1.0)

    # Ust sahanlik
    land_top = [iso(56, 0, 42), iso(76, 0, 42), iso(76, 30, 42), iso(56, 30, 42)]
    c.poly(land_top, (226, 238, 250, 255), (22, 54, 94, 255), 1.0)

    # 5 basamak
    steps = 5
    du = 56.0 / steps
    dw = 42.0 / steps
    for i in range(steps - 1, -1, -1):
        u0 = i * du
        u1 = (i + 1) * du
        wt = (i + 1) * dw
        wb = wt - 3.4
        top_f = [iso(u0, 1, wt), iso(u1, 1, wt), iso(u1, 29, wt), iso(u0, 29, wt)]
        front_f = [iso(u0, 1, wt), iso(u0, 29, wt), iso(u0, 29, wb), iso(u0, 1, wb)]
        c.poly(front_f, (92, 132, 178, 255), (20, 50, 88, 255), 0.9)
        c.poly(top_f, (238, 245, 252, 255), (20, 50, 88, 255), 1.0)

    # On limon saci
    front_str = [iso(0, 30, 0), iso(56, 30, 42), iso(76, 30, 42), iso(76, 30, 31), iso(56, 30, 31), iso(12, 30, 0)]
    c.poly(front_str, (46, 114, 186, 255), (16, 44, 82, 255), 1.2)

    # On korkuluk (dikmeler + ara kayit + belirgin celik kupeste)
    for pu, pw in [(4, 3), (30, 22), (56, 42), (74, 42)]:
        c.line([iso(pu, 30, pw), iso(pu, 30, pw + 24)], (22, 62, 116, 255), 1.7)
    c.line([iso(4, 30, 15), iso(56, 30, 54), iso(74, 30, 54)], (58, 120, 186, 255), 1.2)
    c.line([iso(4, 30, 27), iso(56, 30, 66), iso(74, 30, 66)], (196, 48, 48, 255), 2.1)

    c.save(os.path.join(CAT_DIR, "et_element_SteelStairPro.bmp"), bmp=True)


def make_catalog_icon():
    # Tekla Structures Applications & Components yerel ikon stili:
    # Saf beyaz arka plan (#FFFFFF), baslik/cerceve yok, temiz 3B izometrik celik merdiven
    c = CadCanvas(96, 96, WHITE)
    # Hafif zemin golgesi
    c.poly([(10, 86), (34, 92), (88, 60), (64, 54)], (232, 238, 246, 255), None, 0)

    # 3B izometrik projeksiyon yardimcisi (u: kol boyu, v: merdiven genisligi, w: yukseklik)
    def iso(u, v, w):
        x = 9.0 + u * 0.78 + v * 0.56
        y = 77.0 - u * 0.32 + v * 0.32 - w * 0.86
        return (x, y)

    # Arka limon saci (Trimble mavi ton)
    back_str = [iso(0, 0, 0), iso(56, 0, 44), iso(76, 0, 44), iso(76, 0, 32), iso(56, 0, 32), iso(12, 0, 0)]
    c.poly(back_str, (35, 88, 152, 255), (18, 48, 88, 255), 1.1)

    # Ust sahanlik (3B)
    land_top = [iso(56, 0, 44), iso(76, 0, 44), iso(76, 30, 44), iso(56, 30, 44)]
    land_side = [iso(56, 30, 44), iso(76, 30, 44), iso(76, 30, 39), iso(56, 30, 39)]
    c.poly(land_top, (226, 238, 250, 255), (22, 54, 94, 255), 1.0)
    c.poly(land_side, (124, 156, 192, 255), (22, 54, 94, 255), 1.0)

    # 5 adet 3B celik basamak (arkadan one dogru cizim)
    steps = 5
    du = 56.0 / steps
    dw = 44.0 / steps
    for i in range(steps - 1, -1, -1):
        u0 = i * du
        u1 = (i + 1) * du
        wt = (i + 1) * dw
        wb = wt - 3.6
        top_f = [iso(u0, 1, wt), iso(u1, 1, wt), iso(u1, 29, wt), iso(u0, 29, wt)]
        front_f = [iso(u0, 1, wt), iso(u0, 29, wt), iso(u0, 29, wb), iso(u0, 1, wb)]
        c.poly(front_f, (92, 132, 178, 255), (20, 50, 88, 255), 0.9)
        c.poly(top_f, (238, 245, 252, 255), (20, 50, 88, 255), 1.0)

    # On limon saci (Trimble kurumsal celik mavisi + ust parlama cizgisi)
    front_str = [iso(0, 30, 0), iso(56, 30, 44), iso(76, 30, 44), iso(76, 30, 32), iso(56, 30, 32), iso(12, 30, 0)]
    c.poly(front_str, (46, 114, 186, 255), (16, 44, 82, 255), 1.3)
    c.line([iso(2, 30, 2), iso(56, 30, 43), iso(75, 30, 43)], (140, 190, 238, 255), 1.1)

    c.save(os.path.join(CAT_DIR, "et_element_SteelStair.bmp"), bmp=True)


if __name__ == "__main__":
    # Eski tek-dilli sema dosyalarini temizle
    for f in os.listdir(SCH_DIR):
        if f.endswith(".png"):
            os.remove(os.path.join(SCH_DIR, f))

    for name in (
        "layout_straight", "layout_straight_landing",
        "layout_90_landing_right", "layout_90_landing_left",
        "layout_90_winder3_right", "layout_90_winder3_left",
        "layout_90_winder4_right", "layout_90_winder4_left",
        "layout_180_landing_right", "layout_180_landing_left",
    ):
        make_layout_icon(name)

    for name in (
        "stringer_monocoque", "stringer_dualcoque",
        "stringer_plate_straight", "stringer_plate_sawtooth",
    ):
        make_stringer_icon(name)

    for name in ("tread_framed", "tread_ubent"):
        make_tread_icon(name)

    for name in (
        "pl_start_floor", "pl_start_square", "pl_start_foot", "pl_start_apron",
        "pl_start_bevel", "pl_start_notch",
        "pl_end_plumb", "pl_end_square", "pl_end_stub", "pl_end_notch",
        "pl_end_droptab", "pl_end_flush",
    ):
        make_plate_end_icon(name)

    for name in (
        "rl_mount_auto", "rl_mount_topweld", "rl_mount_topbp",
        "rl_mount_sideplt", "rl_mount_standoff", "rl_mount_treadside", "rl_mount_angle",
    ):
        make_railing_icon(name)

    for lang in ("en", "tr"):
        sch_geo_straight(lang)
        sch_geo_straight_landing(lang)
        sch_geo_90_landing(lang)
        sch_geo_90_winder(lang)
        sch_geo_180_landing(lang)
        sch_stringer_monocoque(lang)
        sch_stringer_dualcoque(lang)
        sch_stringer_plate(lang)
        sch_ends_columns(lang)
        sch_plates_bolts(lang)
        sch_railing(lang)
        sch_railing_conn(lang)
        sch_railing_v2(lang)
        sch_railing_posts(lang)
        sch_railing_infill(lang)
        sch_tread_framed(lang)
        sch_tread_ubent(lang)
        sch_landing(lang)

    make_catalog_icon()
    make_pro_catalog_icon()
    print("ALL BILINGUAL TRANSPARENT ASSETS GENERATED OK")
