"""Draws every image the game uses into Assets/Resources/Art.

Run from the unity/ folder:  python3 Tools/generate_art.py
Needs numpy and Pillow. The images are committed, so you only need this to change the art.
Colours follow stitch_premium_ludo_mobile_game_ui/ludo_club_design_system.md.
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sdf import *  # noqa: E402,F403
from icons import ICONS  # noqa: E402

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Resources', 'Art')
FONTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Resources', 'Fonts')

BLUE, BLUE_DEEP, BLUE_TINT = hexc('#356AE6'), hexc('#003EA6'), hexc('#EEF0FF')
RED, RED_DEEP, RED_TINT = hexc('#F04452'), hexc('#BA1830'), hexc('#FFEDEC')
YEL, YEL_DEEP, YEL_TINT = hexc('#FFCA42'), hexc('#C99512'), hexc('#FFEFD2')
GRN, GRN_DEEP, GRN_TINT = hexc('#22B879'), hexc('#006D44'), hexc('#C0FFD7')
NAVY = hexc('#171D35')
WHITE = (1, 1, 1, 1)
COLORS = {
    'red': (RED, RED_DEEP, RED_TINT),
    'green': (GRN, GRN_DEEP, GRN_TINT),
    'yellow': (YEL, YEL_DEEP, YEL_TINT),
    'blue': (BLUE, BLUE_DEEP, BLUE_TINT),
}


def lighten(c, t):
    return tuple(c[i] + (1 - c[i]) * t for i in range(3)) + (c[3],)


def darken(c, t):
    return tuple(c[i] * (1 - t) for i in range(3)) + (c[3],)


def alpha(c, a):
    return c[:3] + (a,)


def out(*parts):
    p = os.path.join(ROOT, *parts)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    return p


# ------------------------------------------------------------------ icons

def make_icons():
    s = 4.0
    for name, fn in ICONS.items():
        f = fn()
        c = Canvas(96, 96)
        c.fill(lambda X, Y, f=f: f(X / s, Y / s) * s, WHITE)
        c.save(out('Icons', name + '.png'))


# ------------------------------------------------------------------- dice

PIPS = {
    1: [(1, 1)], 2: [(0, 0), (2, 2)], 3: [(0, 0), (1, 1), (2, 2)],
    4: [(0, 0), (2, 0), (0, 2), (2, 2)], 5: [(0, 0), (2, 0), (1, 1), (0, 2), (2, 2)],
    6: [(0, 0), (2, 0), (0, 1), (2, 1), (0, 2), (2, 2)],
}

DICE_SKINS = {
    'classic': dict(top=hexc('#FFFFFF'), bottom=hexc('#E3E7F5'), lip=hexc('#AEB4CE'), pip=NAVY, one=RED, shine=0.9),
    'sapphire': dict(top=hexc('#6E9BFF'), bottom=hexc('#1D4BD0'), lip=hexc('#0F2F86'), pip=hexc('#FFFFFF'), one=hexc('#9FE8FF'), shine=0.45),
    'ember': dict(top=hexc('#FF7A62'), bottom=hexc('#C81E2B'), lip=hexc('#7A0E18'), pip=hexc('#FFD24D'), one=hexc('#FFE58A'), shine=0.35),
}


def make_dice():
    S = 192
    for skin, k in DICE_SKINS.items():
        for v in range(1, 7):
            c = Canvas(S, S)
            c.glow(box(96, 104, 76, 76, 30), alpha(NAVY, 0.35), 16)
            c.fill(box(96, 102, 80, 80, 32), k['lip'])
            c.fill_v(box(96, 92, 80, 80, 32), k['top'], k['bottom'], 12, 172)
            c.fill_v(box(96, 66, 62, 34, 26), alpha(WHITE, k['shine'] * 0.55), alpha(WHITE, 0), 32, 100)
            step = 42
            for gx, gy in PIPS[v]:
                x, y = 96 + (gx - 1) * step, 92 + (gy - 1) * step
                r = 22 if v == 1 else 15
                col = k['one'] if v == 1 else k['pip']
                c.fill(circle(x, y + 1.5, r), darken(col, 0.35))
                c.fill_radial(circle(x, y, r), lighten(col, 0.18), col, x - r * 0.3, y - r * 0.4, r * 1.4)
                c.fill(circle(x - r * 0.32, y - r * 0.36, r * 0.28), alpha(WHITE, 0.55))
            c.save(out('Dice', f'dice_{skin}_{v}.png'))


# ----------------------------------------------------------------- tokens

def pawn_shapes():
    head = circle(64, 46, 25)
    collar = ellipse(64, 80, 21, 7)
    body = union(poly([(37, 126), (52, 82), (76, 82), (91, 126)]), ellipse(64, 126, 27, 9))
    base = union(ellipse(64, 128, 44, 15), rect(20, 120, 108, 128))
    base_top = ellipse(64, 120, 44, 14)
    return head, collar, body, base, base_top


def make_tokens():
    W, H = 128, 160
    for skin in ('classic', 'neon_crown'):
        for name, (main, deep, tint) in COLORS.items():
            c = Canvas(W, H)
            head, collar, body, base, base_top = pawn_shapes()
            sil = union(head, collar, body, base, base_top)
            c.glow(ellipse(64, 138, 46, 14), alpha(NAVY, 0.45), 10)
            edge = hexc('#E8B931') if skin == 'neon_crown' else darken(deep, 0.15)
            c.fill(grow(sil, 4), edge)
            if skin == 'neon_crown':
                c.fill(grow(sil, 2), lighten(hexc('#FFE27A'), 0.1))
            lit = lighten(main, 0.35)
            c.fill_v(base, darken(main, 0.05), deep, 112, 142)
            c.fill_v(base_top, lighten(main, 0.2), main, 106, 134)
            c.fill_radial(body, lit, darken(main, 0.12), 54, 88, 52)
            c.fill_v(collar, lighten(main, 0.3), darken(main, 0.1), 72, 88)
            c.fill_radial(head, lighten(main, 0.5), darken(main, 0.08), 52, 34, 40)
            c.fill(ellipse(53, 34, 9, 7), alpha(WHITE, 0.75))
            c.fill(ellipse(50, 98, 4, 12), alpha(WHITE, 0.35))
            if skin == 'neon_crown':
                crown = poly([(48, 30), (55, 37), (64, 24), (73, 37), (80, 30), (77, 48), (51, 48)])
                c.fill(grow(crown, 2.5), hexc('#8A5A00'))
                c.fill_v(crown, hexc('#FFF1A6'), hexc('#F2B522'), 24, 48)
                for x, y in ((48, 29), (64, 23), (80, 29)):
                    c.fill(circle(x, y, 3.2), hexc('#FFF6C7'))
            c.save(out('Tokens', f'token_{skin}_{name}.png'))


# ------------------------------------------------------------------ board

TRACK = []
for col in range(1, 6): TRACK.append((6, col))
for row in range(5, -1, -1): TRACK.append((row, 6))
TRACK.append((0, 7))
for row in range(0, 6): TRACK.append((row, 8))
for col in range(9, 15): TRACK.append((6, col))
TRACK.append((7, 14))
for col in range(14, 8, -1): TRACK.append((8, col))
for row in range(9, 15): TRACK.append((row, 8))
TRACK.append((14, 7))
for row in range(14, 8, -1): TRACK.append((row, 6))
for col in range(5, -1, -1): TRACK.append((8, col))
TRACK.append((7, 0))
TRACK.append((6, 0))
assert len(TRACK) == 52
START = {'red': 0, 'green': 13, 'yellow': 26, 'blue': 39}
SAFE = {0, 8, 13, 21, 26, 34, 39, 47}
YARD = {'red': (0, 0), 'green': (0, 9), 'yellow': (9, 9), 'blue': (9, 0)}


def home_col(name, i):
    return {'red': (7, 1 + i), 'green': (1 + i, 7), 'yellow': (7, 13 - i), 'blue': (13 - i, 7)}[name]


BOARD_SKINS = {
    'classic': dict(bg=hexc('#FFFFFF'), cell=hexc('#FFFFFF'), line=hexc('#D5D9EA'), star=hexc('#C3C7DA'),
                    inner=hexc('#FFFFFF'), spot_ring=None, frame=None, center_star=hexc('#FFFFFF')),
    'golden_palace': dict(bg=hexc('#FFF7E2'), cell=hexc('#FFFBF0'), line=hexc('#E2C987'), star=hexc('#D9B65C'),
                          inner=hexc('#FFF7E2'), spot_ring=hexc('#D4A537'), frame=hexc('#D4A537'), center_star=hexc('#FFE08A')),
    'night': dict(bg=hexc('#1B2140'), cell=hexc('#252D55'), line=hexc('#36407A'), star=hexc('#4D5899'),
                  inner=hexc('#1B2140'), spot_ring=None, frame=None, center_star=hexc('#FFFFFF')),
}


def make_board(skin, cell=64):
    k = BOARD_SKINS[skin]
    S = cell * 15
    c = Canvas(S, S)
    clip = box(S / 2, S / 2, S / 2, S / 2, cell * 0.45)
    c.fill(clip, k['bg'])

    def cbox(row, col, inset=0.0, r=6):
        return box(col * cell + cell / 2, row * cell + cell / 2, cell / 2 - inset, cell / 2 - inset, r)

    # track and home columns
    for i, (row, col) in enumerate(TRACK):
        c.fill(cbox(row, col, 1.0, 7), k['line'])
        c.fill(cbox(row, col, 2.5, 6), k['cell'])
    for name, (main, deep, tint) in COLORS.items():
        for i in range(5):
            row, col = home_col(name, i)
            c.fill(cbox(row, col, 1.0, 7), darken(main, 0.12))
            c.fill_v(cbox(row, col, 2.5, 6), lighten(main, 0.12), main, row * cell, row * cell + cell)
        row, col = TRACK[START[name]]
        c.fill(cbox(row, col, 1.0, 7), darken(main, 0.12))
        c.fill_v(cbox(row, col, 2.5, 6), lighten(main, 0.12), main, row * cell, row * cell + cell)
        # arrow into the home column
        row, col = TRACK[(START[name] + 50) % 52]
        cx, cy = col * cell + cell / 2, row * cell + cell / 2
        ang = {'red': 0, 'green': 90, 'yellow': 180, 'blue': 270}[name]
        arrow = rotate(poly([(cx - 16, cy - 13), (cx + 14, cy), (cx - 16, cy + 13), (cx - 8, cy)]), cx, cy, ang)
        c.fill(arrow, main)
    for idx in SAFE:
        row, col = TRACK[idx]
        cx, cy = col * cell + cell / 2, row * cell + cell / 2
        is_start = idx in START.values()
        c.fill(star(cx, cy + 1, cell * 0.3, cell * 0.13), WHITE if is_start else k['star'])

    # yards
    for name, (main, deep, tint) in COLORS.items():
        r0, c0 = YARD[name]
        x0, y0 = c0 * cell, r0 * cell
        corner_r = cell * 0.45
        yard = inter(rect(x0 + 2, y0 + 2, x0 + 6 * cell - 2, y0 + 6 * cell - 2, cell * 0.28), clip)
        c.fill(yard, darken(main, 0.1))
        c.fill_v(inter(rect(x0 + 5, y0 + 5, x0 + 6 * cell - 5, y0 + 6 * cell - 7, cell * 0.25), clip),
                 lighten(main, 0.1), main, y0, y0 + 6 * cell)
        inner = rect(x0 + cell * 0.85, y0 + cell * 0.85, x0 + cell * 5.15, y0 + cell * 5.15, cell * 0.55)
        c.glow(move(inner, 0, 6), alpha(darken(deep, 0.4), 0.35), 14)
        c.fill(inner, k['inner'])
        if k['frame']:
            c.fill(outline(inner, 4), k['frame'])
        for dx, dy in ((2, 2), (4, 2), (2, 4), (4, 4)):
            cx, cy = x0 + dx * cell, y0 + dy * cell
            c.fill(circle(cx, cy + 3, cell * 0.62), alpha(darken(main, 0.4), 0.25))
            c.fill_radial(circle(cx, cy, cell * 0.62), lighten(main, 0.35), main, cx - 12, cy - 14, cell * 0.8)
            c.fill(circle(cx, cy, cell * 0.42), tint if skin != 'night' else darken(main, 0.35))
            if k['spot_ring']:
                c.fill(ring(cx, cy, cell * 0.62, 3), k['spot_ring'])

    # centre
    x6, x9 = 6 * cell, 9 * cell
    m = 7.5 * cell
    tri = {
        'red': [(x6, x6), (m, m), (x6, x9)],
        'green': [(x6, x6), (x9, x6), (m, m)],
        'yellow': [(x9, x6), (x9, x9), (m, m)],
        'blue': [(x6, x9), (m, m), (x9, x9)],
    }
    c.fill(rect(x6, x6, x9, x9), k['line'])
    for name, pts in tri.items():
        main, deep, tint = COLORS[name]
        cx = sum(p[0] for p in pts) / 3
        cy = sum(p[1] for p in pts) / 3
        c.fill_radial(grow(poly(pts), -2.5), lighten(main, 0.25), main, cx, cy, cell * 1.6)
    c.fill(star(m, m + 2, cell * 0.62, cell * 0.27), alpha(NAVY, 0.25))
    c.fill(star(m, m, cell * 0.6, cell * 0.26), k['center_star'])
    if k['frame']:
        c.fill(outline(grow(clip, -3), 6), k['frame'])
    c.erase(lambda X, Y: -clip(X, Y))
    c.save(out('Board', f'board_{skin}.png'))


# ----------------------------------------------------------- misc pieces

def make_coin():
    c = Canvas(128, 128)
    c.fill(circle(64, 68, 58), hexc('#B7791F'))
    c.fill_v(circle(64, 62, 58), hexc('#FFE27A'), hexc('#F2A91E'), 6, 120)
    c.fill_v(circle(64, 62, 44), hexc('#F5B42A'), hexc('#FFD95A'), 18, 106)
    c.fill(ring(64, 62, 44, 3), alpha(hexc('#B7791F'), 0.6))
    c.fill(star(64, 64, 26, 11), hexc('#C98A12'))
    c.fill(star(64, 61, 26, 11), hexc('#FFF0A8'))
    c.fill(ellipse(44, 34, 14, 7), alpha(WHITE, 0.55))
    c.save(out('coin.png'))


def make_glow():
    c = Canvas(256, 256)
    c.fill_radial(circle(128, 128, 128), (1, 1, 1, 1), (1, 1, 1, 0), 128, 128, 128)
    c.save(out('glow.png'))
    c = Canvas(256, 256)
    c.fill(ring(128, 128, 112, 18), WHITE, soft=14)
    c.save(out('glow_ring.png'))


def make_rays():
    S = 512
    c = Canvas(S, S)
    n = 16
    for i in range(n):
        a0 = math.radians(i * 360 / n)
        a1 = math.radians(i * 360 / n + 360 / n * 0.5)
        pts = [(S / 2, S / 2), (S / 2 + math.cos(a0) * S, S / 2 + math.sin(a0) * S), (S / 2 + math.cos(a1) * S, S / 2 + math.sin(a1) * S)]
        c.fill(poly(pts), WHITE)
    fade = Canvas(S, S)
    img = c.image()
    mask = Image.new('L', (S, S), 0)
    md = ImageDraw.Draw(mask)
    for r in range(S // 2, 0, -2):
        v = int(255 * (1 - r / (S / 2)) ** 1.4)
        md.ellipse([S / 2 - r, S / 2 - r, S / 2 + r, S / 2 + r], fill=v)
    a = Image.fromarray((np.array(img.split()[3], dtype=float) * np.array(mask, dtype=float) / 255).astype(np.uint8))
    img.putalpha(a)
    img.save(out('rays.png'))


def make_trophy():
    S = 512
    c = Canvas(S, S)
    gold_top, gold_bot, gold_dark = hexc('#FFE98A'), hexc('#F2A61B'), hexc('#B26B00')
    cup = union(inter(ellipse(256, 150, 150, 190), below(110)), rect(106, 96, 406, 126, 10))
    handles = union(arc(120, 190, 58, 26, 90, 270), arc(392, 190, 58, 26, 270, 90))
    stem = union(poly([(226, 318), (286, 318), (300, 372), (212, 372)]), ellipse(256, 318, 46, 14))
    base = union(rect(170, 372, 342, 404, 12), rect(140, 404, 372, 452, 16))
    c.glow(ellipse(256, 466, 170, 24), alpha(NAVY, 0.4), 20)
    c.fill(grow(union(cup, handles, stem), 6), gold_dark)
    c.fill_v(handles, gold_top, gold_bot, 120, 260)
    c.fill_v(cup, gold_top, gold_bot, 96, 340)
    c.fill_v(stem, gold_bot, gold_dark, 318, 372)
    c.fill_v(rect(106, 96, 406, 126, 10), lighten(gold_top, 0.3), gold_top, 96, 126)
    c.fill(ellipse(256, 112, 140, 12), alpha(gold_dark, 0.35))
    c.fill(grow(base, 5), hexc('#0E1226'))
    c.fill_v(rect(170, 372, 342, 404, 12), hexc('#3B4677'), hexc('#232B4D'), 372, 404)
    c.fill_v(rect(140, 404, 372, 452, 16), hexc('#2E3761'), hexc('#171D35'), 404, 452)
    c.fill(rect(206, 418, 306, 438, 6), gold_bot)
    c.fill(star(256, 214, 62, 26), gold_dark)
    c.fill_v(star(256, 208, 62, 26), hexc('#FFFBE0'), hexc('#FFD54A'), 150, 260)
    c.fill(rotate(ellipse(178, 170, 18, 64), 178, 170, 12), alpha(WHITE, 0.45))
    c.fill(rotate(ellipse(206, 132, 8, 16), 206, 132, 12), alpha(WHITE, 0.6))
    c.save(out('trophy.png'))


def make_logo():
    S = 512
    c = Canvas(S, S)
    m = S / 2
    diamond = rotate(box(m, m, 160, 160, 46), m, m, 45)
    c.glow(move(diamond, 0, 18), alpha(hexc('#000000'), 0.45), 28)
    c.fill(grow(diamond, 10), WHITE)
    parts = [('red', -1, -1), ('green', 1, -1), ('yellow', 1, 1), ('blue', -1, 1)]
    for name, sx, sy in parts:
        main, deep, tint = COLORS[name]
        q = inter(diamond, rotate(lambda X, Y, sx=sx, sy=sy: np.maximum(-(X - m) * sx + 5, -(Y - m) * sy + 5), m, m, 45))
        c.fill_radial(q, lighten(main, 0.3), main, m + sx * 60, m + sy * 60 - 40, 220)
    die = box(m, m, 74, 74, 22)
    c.fill(move(die, 0, 10), hexc('#AEB4CE'))
    c.fill_v(die, WHITE, hexc('#E3E7F5'), m - 74, m + 74)
    for gx, gy in PIPS[5]:
        c.fill(circle(m + (gx - 1) * 36, m + (gy - 1) * 36, 12), NAVY)
    crown = poly([(m - 70, 70), (m - 36, 100), (m, 44), (m + 36, 100), (m + 70, 70), (m + 56, 132), (m - 56, 132)])
    c.fill(grow(crown, 8), hexc('#8A5A00'))
    c.fill_v(crown, hexc('#FFF1A6'), hexc('#F2B522'), 44, 132)
    for x, y in ((m - 70, 66), (m, 40), (m + 70, 66)):
        c.fill(circle(x, y, 11), hexc('#FFF6C7'))
    c.save(out('logo.png'))


def make_frames():
    S = 256
    # flame
    c = Canvas(S, S)
    for i in range(14):
        a = i * 360 / 14
        tip = rotate(poly([(128 - 16, 30), (128, -4), (128 + 16, 30)]), 128, 128, a)
        c.fill(grow(tip, 3), hexc('#FF7A1A'))
    c.fill_radial(ring(128, 128, 104, 22), hexc('#FFD54A'), hexc('#F04452'), 128, 128, 120)
    c.fill(ring(128, 128, 104, 22), alpha(hexc('#FF8A2A'), 0.35))
    c.erase(circle(128, 128, 93))
    c.save(out('Frames', 'frame_flame.png'))
    # grandmaster
    c = Canvas(S, S)
    c.fill(ring(128, 128, 106, 26), hexc('#8A5A00'))
    c.fill_v(ring(128, 128, 106, 20), hexc('#FFF1A6'), hexc('#E0A21C'), 0, 256)
    c.fill(ring(128, 128, 106, 4), alpha(hexc('#8A5A00'), 0.5))
    for a in (-90, -130, -50, -165, -15):
        x = 128 + math.cos(math.radians(a)) * 106
        y = 128 + math.sin(math.radians(a)) * 106
        c.fill(star(x, y, 22 if a == -90 else 15, 9 if a == -90 else 6.5), hexc('#8A5A00'))
        c.fill(star(x, y - 1, 19 if a == -90 else 13, 8 if a == -90 else 5.5), hexc('#FFF3B0'))
    c.erase(circle(128, 128, 92))
    c.save(out('Frames', 'frame_grandmaster.png'))


def make_wheel():
    S = 512
    m = S / 2
    c = Canvas(S, S)
    cols = [BLUE, RED, YEL, GRN, hexc('#8E5CF7'), hexc('#FF8A2A')]
    c.glow(circle(m, m + 10, 236), alpha(NAVY, 0.45), 20)
    c.fill(circle(m, m, 246), hexc('#1D2547'))
    c.fill(circle(m, m, 232), hexc('#F5C84A'))
    for i, col in enumerate(cols):
        a0 = -90 - 30 + i * 60
        pts = [(m, m)]
        for k in range(0, 61, 5):
            a = math.radians(a0 + k)
            pts.append((m + math.cos(a) * 220, m + math.sin(a) * 220))
        c.fill_radial(grow(poly(pts), -3), lighten(col, 0.25), col, m, m, 220)
    for i in range(24):
        a = math.radians(i * 15)
        c.fill(circle(m + math.cos(a) * 232, m + math.sin(a) * 232, 5), WHITE if i % 2 == 0 else hexc('#FFF3B0'))
    c.save(out('wheel.png'))
    p = Canvas(96, 112)
    tri = poly([(16, 14), (80, 14), (48, 96)])
    p.glow(move(tri, 0, 6), alpha(NAVY, 0.5), 10)
    p.fill(grow(tri, 7), WHITE)
    p.fill_v(tri, lighten(RED, 0.2), RED_DEEP, 14, 96)
    p.save(out('wheel_pointer.png'))
    h = Canvas(128, 128)
    h.glow(circle(64, 70, 48), alpha(NAVY, 0.4), 12)
    h.fill(circle(64, 64, 50), WHITE)
    h.fill_v(circle(64, 64, 42), hexc('#FFE27A'), hexc('#F2A91E'), 22, 106)
    h.fill(star(64, 66, 26, 11), WHITE)
    h.save(out('wheel_hub.png'))


# --------------------------------------------------------------- stickers

def face(c, base=YEL, edge=hexc('#E09A12')):
    c.fill(circle(80, 84, 64), alpha(NAVY, 0.25))
    c.fill(circle(80, 80, 64), edge)
    c.fill_radial(circle(80, 80, 60), lighten(base, 0.35), base, 62, 56, 80)


def make_stickers():
    S = 160
    def save(c, name):
        c.save(out('Stickers', name + '.png'))

    brown = hexc('#5B3A1A')
    # laugh
    c = Canvas(S, S); face(c)
    c.fill(arc(56, 66, 12, 6, 200, 340), brown); c.fill(arc(104, 66, 12, 6, 200, 340), brown)
    c.fill(inter(circle(80, 88, 34), below(88)), brown)
    c.fill(inter(circle(80, 88, 34), inter(below(88), above(100))), WHITE)
    c.fill(inter(circle(80, 88, 30), below(112)), hexc('#F05A6A'))
    for sx in (-1, 1):
        c.fill(ellipse(80 + sx * 60, 92, 12, 18), hexc('#59C3FF'))
    save(c, 'laugh')
    # wow
    c = Canvas(S, S); face(c)
    c.fill(ellipse(58, 64, 8, 11), brown); c.fill(ellipse(102, 64, 8, 11), brown)
    c.fill(ellipse(80, 108, 15, 19), brown)
    save(c, 'wow')
    # angry
    c = Canvas(S, S); face(c, hexc('#FF6B4A'), hexc('#C8321E'))
    c.fill(line(40, 52, 70, 64, 8), brown); c.fill(line(120, 52, 90, 64, 8), brown)
    c.fill(circle(58, 76, 7), brown); c.fill(circle(102, 76, 7), brown)
    c.fill(arc(80, 128, 24, 8, 220, 320), brown)
    save(c, 'angry')
    # sad
    c = Canvas(S, S); face(c)
    c.fill(circle(58, 70, 7), brown); c.fill(circle(102, 70, 7), brown)
    c.fill(arc(80, 128, 24, 8, 220, 320), brown)
    c.fill(union(circle(106, 100, 9), poly([(99, 96), (113, 96), (106, 80)])), hexc('#59C3FF'))
    save(c, 'sad')
    # cool
    c = Canvas(S, S); face(c)
    glasses = union(box(56, 66, 22, 14, 8), box(104, 66, 22, 14, 8), line(30, 60, 130, 60, 6))
    c.fill(glasses, NAVY)
    c.fill(ellipse(48, 62, 7, 4), alpha(WHITE, 0.5)); c.fill(ellipse(96, 62, 7, 4), alpha(WHITE, 0.5))
    c.fill(arc(80, 92, 24, 8, 30, 150), brown)
    save(c, 'cool')
    # fire
    c = Canvas(S, S)
    f = ICONS['fire']()
    s = 6
    c.fill_v(lambda X, Y: f((X - 8) / s, (Y - 6) / s) * s, hexc('#FFD54A'), hexc('#F04452'), 20, 150)
    save(c, 'fire')
    # thumbs up
    c = Canvas(S, S)
    hand = union(box(86, 96, 36, 34, 18), poly([(56, 72), (72, 26), (90, 30), (88, 66)]), rect(30, 74, 52, 136, 8))
    c.fill(grow(hand, 5), hexc('#C77A14'))
    c.fill_v(union(box(86, 96, 36, 34, 18), poly([(56, 72), (72, 26), (90, 30), (88, 66)])), hexc('#FFE08A'), hexc('#FFC23A'), 26, 130)
    c.fill_v(rect(30, 74, 52, 136, 8), hexc('#5B8CFF'), BLUE_DEEP, 74, 136)
    for y in (82, 100, 118):
        c.fill(line(96, y, 118, y, 3), alpha(hexc('#C77A14'), 0.6))
    save(c, 'thumbs')
    # party
    c = Canvas(S, S)
    cone = poly([(22, 140), (60, 46), (116, 102)])
    c.fill(grow(cone, 4), hexc('#8A5A00'))
    c.fill_v(cone, hexc('#FFD54A'), hexc('#FF8A2A'), 46, 140)
    c.fill(line(40, 96, 76, 112, 7), RED); c.fill(line(50, 72, 94, 92, 7), BLUE)
    for (x, y, col) in ((96, 30, RED), (122, 50, GRN), (136, 84, BLUE), (84, 14, YEL), (130, 22, hexc('#8E5CF7'))):
        c.fill(rotate(box(x, y, 6, 3, 2), x, y, x * 3), col)
    c.fill(arc(112, 40, 18, 5, 180, 300), GRN)
    save(c, 'party')
    # wave (open hand)
    c = Canvas(S, S)
    palm = union(box(80, 104, 32, 30, 20), line(56, 64, 56, 104, 15), line(74, 46, 74, 100, 15), line(92, 48, 92, 100, 15), line(108, 62, 108, 104, 14), line(46, 112, 30, 88, 15))
    c.fill(grow(palm, 4), hexc('#C77A14'))
    c.fill_v(palm, hexc('#FFE08A'), hexc('#FFC23A'), 40, 140)
    c.fill(arc(126, 48, 16, 5, 280, 20), alpha(BLUE, 0.8)); c.fill(arc(126, 48, 28, 5, 285, 15), alpha(BLUE, 0.5))
    save(c, 'wave')
    # thanks (folded hands)
    c = Canvas(S, S)
    left = union(poly([(78, 30), (78, 120), (42, 132), (50, 84)]), rect(36, 118, 74, 150, 8))
    right = union(poly([(82, 30), (82, 120), (118, 132), (110, 84)]), rect(86, 118, 124, 150, 8))
    c.fill(grow(union(left, right), 4), hexc('#C77A14'))
    c.fill_v(union(left, right), hexc('#FFE08A'), hexc('#FFC23A'), 30, 150)
    c.fill(line(80, 34, 80, 118, 2.5), alpha(hexc('#C77A14'), 0.7))
    for (x, y) in ((40, 40), (120, 40), (28, 70)):
        c.fill(star(x, y, 10, 4), YEL)
    save(c, 'thanks')


# ----------------------------------------------------------- illustrations

def paste(base, path, size, center, angle=0):
    im = Image.open(path).convert('RGBA')
    im = im.resize(size, Image.LANCZOS)
    if angle:
        im = im.rotate(angle, resample=Image.BICUBIC, expand=True)
    x = int(center[0] - im.width / 2)
    y = int(center[1] - im.height / 2)
    base.alpha_composite(im, (x, y))


def shadow(base, box_, radius, blur, alpha_=90):
    sh = Image.new('RGBA', base.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(sh)
    d.rounded_rectangle(box_, radius, fill=(23, 29, 53, alpha_))
    sh = sh.filter(ImageFilter.GaussianBlur(blur))
    base.alpha_composite(sh)


def make_illustrations():
    W, H = 720, 560
    # board with tokens and dice
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    b = Image.open(out('Board', 'board_classic.png')).convert('RGBA').resize((400, 400), Image.LANCZOS)
    frame = Image.new('RGBA', (440, 440), (0, 0, 0, 0))
    fd = ImageDraw.Draw(frame)
    fd.rounded_rectangle((0, 0, 439, 439), 36, fill=(23, 29, 53, 255))
    frame.alpha_composite(b, (20, 20))
    frame = frame.rotate(-12, resample=Image.BICUBIC, expand=True)
    shadow(im, (150, 110, 580, 540), 60, 22, 110)
    im.alpha_composite(frame, (int(W / 2 - frame.width / 2), int(H / 2 - frame.height / 2) + 6))
    paste(im, out('Tokens', 'token_classic_red.png'), (84, 105), (250, 215), 8)
    paste(im, out('Tokens', 'token_classic_green.png'), (84, 105), (470, 200), -6)
    paste(im, out('Tokens', 'token_classic_blue.png'), (96, 120), (300, 380), -4)
    paste(im, out('Tokens', 'token_classic_yellow.png'), (84, 105), (500, 380), 10)
    paste(im, out('Dice', 'dice_classic_6.png'), (150, 150), (590, 120), -18)
    paste(im, out('Dice', 'dice_ember_5.png'), (120, 120), (120, 460), 20)
    im.save(out('illus_board.png'), optimize=True)

    # friends
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    font = ImageFont.truetype(os.path.join(FONTS, 'Fredoka-Bold.ttf'), 40)
    mono = ImageFont.truetype(os.path.join(FONTS, 'SourceCodePro-Bold.ttf'), 40)
    shadow(im, (150, 70, 570, 230), 40, 16, 80)
    card = ImageDraw.Draw(im)
    card.rounded_rectangle((150, 60, 570, 220), 40, fill=(255, 255, 255, 255))
    card.text((360, 108), 'ROOM CODE', font=font, fill=(115, 118, 133, 255), anchor='mm')
    card.text((360, 168), 'LUDO-8492', font=mono, fill=(23, 29, 53, 255), anchor='mm')
    for i, (name, col) in enumerate((('red', RED), ('green', GRN), ('yellow', YEL), ('blue', BLUE))):
        x = 150 + i * 140
        y = 370 + (20 if i % 2 else 0)
        shadow(im, (x - 60, y - 54, x + 60, y + 66), 60, 12, 70)
        d = ImageDraw.Draw(im)
        c255 = tuple(int(v * 255) for v in col[:3])
        d.ellipse((x - 62, y - 62, x + 62, y + 62), fill=(255, 255, 255, 255))
        d.ellipse((x - 54, y - 54, x + 54, y + 54), fill=c255 + (255,))
        paste(im, out('Icons', 'person.png'), (72, 72), (x, y))
    for (x, y, name) in ((110, 250, 'thumbs'), (610, 260, 'party'), (380, 500, 'laugh')):
        paste(im, out('Stickers', name + '.png'), (96, 96), (x, y))
    im.save(out('illus_friends.png'), optimize=True)

    # trophy
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    rays = Image.open(out('rays.png')).convert('RGBA').resize((620, 620), Image.LANCZOS)
    r = np.array(rays, dtype=float)
    r[..., :3] = np.array([255, 214, 102])
    r[..., 3] *= 0.55
    im.alpha_composite(Image.fromarray(r.astype(np.uint8)), (50, -40))
    paste(im, out('trophy.png'), (380, 380), (360, 250))
    for (x, y, s) in ((150, 120, 40), (590, 100, 52), (620, 330, 34), (110, 340, 30)):
        c = Canvas(s * 2, s * 2)
        c.fill(star(s, s, s * 0.95, s * 0.4), YEL)
        im.alpha_composite(c.image(), (x - s, y - s))
    paste(im, out('coin.png'), (96, 96), (200, 470))
    paste(im, out('coin.png'), (80, 80), (530, 480))
    im.save(out('illus_trophy.png'), optimize=True)


if __name__ == '__main__':
    os.makedirs(ROOT, exist_ok=True)
    make_icons()
    make_dice()
    make_tokens()
    for skin in BOARD_SKINS:
        make_board(skin)
    make_coin()
    make_glow()
    make_rays()
    make_trophy()
    make_logo()
    make_frames()
    make_wheel()
    make_stickers()
    make_illustrations()
    print('art written to', os.path.normpath(ROOT))
