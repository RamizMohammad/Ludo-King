"""Tiny numpy SDF rasteriser used by generate_art.py. y points down, sizes in pixels."""
import numpy as np
from PIL import Image


def hexc(h, a=1.0):
    h = h.lstrip('#')
    return (int(h[0:2], 16) / 255, int(h[2:4], 16) / 255, int(h[4:6], 16) / 255, a)


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.rgb = np.zeros((h, w, 3))
        self.a = np.zeros((h, w))
        yy, xx = np.mgrid[0:h, 0:w]
        self.X = xx + 0.5
        self.Y = yy + 0.5

    def _blend(self, cov, rgb):
        a = cov
        out_a = a + self.a * (1 - a)
        safe = np.where(out_a > 1e-6, out_a, 1)
        for i in range(3):
            src = rgb[..., i] if np.ndim(rgb) == 3 else rgb[i]
            self.rgb[..., i] = np.where(out_a > 1e-6, (src * a + self.rgb[..., i] * self.a * (1 - a)) / safe, self.rgb[..., i])
        self.a = out_a

    def fill(self, sdf, color, soft=1.0):
        d = sdf(self.X, self.Y)
        cov = np.clip(0.5 - d / soft, 0, 1) * color[3]
        self._blend(cov, color[:3])

    def fill_v(self, sdf, top, bottom, y0, y1, soft=1.0):
        d = sdf(self.X, self.Y)
        t = np.clip((self.Y - y0) / max(1, y1 - y0), 0, 1)[..., None]
        top = np.array(top); bottom = np.array(bottom)
        col = top[None, None, :] * (1 - t) + bottom[None, None, :] * t
        cov = np.clip(0.5 - d / soft, 0, 1) * col[..., 3]
        self._blend(cov, col[..., :3])

    def fill_radial(self, sdf, inner, outer, cx, cy, r, soft=1.0):
        d = sdf(self.X, self.Y)
        t = np.clip(np.hypot(self.X - cx, self.Y - cy) / r, 0, 1)[..., None]
        inner = np.array(inner); outer = np.array(outer)
        col = inner[None, None, :] * (1 - t) + outer[None, None, :] * t
        cov = np.clip(0.5 - d / soft, 0, 1) * col[..., 3]
        self._blend(cov, col[..., :3])

    def glow(self, sdf, color, blur):
        d = sdf(self.X, self.Y)
        t = np.clip((d + blur * 0.2) / blur, 0, 1)
        cov = (1 - t * t * (3 - 2 * t)) * color[3]
        self._blend(cov, color[:3])

    def erase(self, sdf, soft=1.0):
        d = sdf(self.X, self.Y)
        cov = np.clip(0.5 - d / soft, 0, 1)
        self.a = self.a * (1 - cov)

    def image(self):
        rgb = self.rgb.copy()
        # bleed colour into transparent pixels so filtering has no dark fringe
        for _ in range(3):
            m = self.a > 0
            acc = np.zeros_like(rgb); n = np.zeros(self.a.shape)
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    sm = np.roll(np.roll(m, dy, 0), dx, 1)
                    sr = np.roll(np.roll(rgb, dy, 0), dx, 1)
                    acc += sr * sm[..., None]; n += sm
            fillm = (~m) & (n > 0)
            rgb[fillm] = acc[fillm] / n[fillm][:, None]
            self.a = np.where(fillm, 1e-9, self.a)  # mark as filled for next pass
        a = np.where(self.a < 1e-6, 0, self.a)
        arr = np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)])
        return Image.fromarray((arr * 255 + 0.5).astype(np.uint8), 'RGBA')

    def save(self, path):
        self.image().save(path, optimize=True)


# ---------------------------------------------------------------- shapes

def circle(cx, cy, r):
    return lambda X, Y: np.hypot(X - cx, Y - cy) - r


def ellipse(cx, cy, rx, ry):
    m = min(rx, ry)
    return lambda X, Y: (np.hypot((X - cx) / rx, (Y - cy) / ry) - 1) * m


def ring(cx, cy, r, t):
    return lambda X, Y: np.abs(np.hypot(X - cx, Y - cy) - r) - t / 2


def box(cx, cy, hw, hh, r=0.0):
    r = min(r, hw, hh)
    def f(X, Y):
        qx = np.abs(X - cx) - hw + r
        qy = np.abs(Y - cy) - hh + r
        return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r
    return f


def rect(x0, y0, x1, y1, r=0.0):
    return box((x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2, (y1 - y0) / 2, r)


def line(ax, ay, bx, by, t):
    def f(X, Y):
        pax, pay = X - ax, Y - ay
        bax, bay = bx - ax, by - ay
        l2 = bax * bax + bay * bay
        h = np.clip((pax * bax + pay * bay) / l2, 0, 1) if l2 > 0 else 0
        return np.hypot(pax - bax * h, pay - bay * h) - t / 2
    return f


def polyline(pts, t):
    return union(*[line(pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], t) for i in range(len(pts) - 1)])


def poly(pts):
    v = np.array(pts, dtype=float)
    n = len(v)
    def f(X, Y):
        d = (X - v[0, 0]) ** 2 + (Y - v[0, 1]) ** 2
        s = np.ones_like(X)
        j = n - 1
        for i in range(n):
            ex, ey = v[j, 0] - v[i, 0], v[j, 1] - v[i, 1]
            wx, wy = X - v[i, 0], Y - v[i, 1]
            ee = ex * ex + ey * ey
            h = np.clip((wx * ex + wy * ey) / ee, 0, 1) if ee > 0 else 0
            bx, by = wx - ex * h, wy - ey * h
            d = np.minimum(d, bx * bx + by * by)
            c1 = Y >= v[i, 1]; c2 = Y < v[j, 1]; c3 = ex * wy > ey * wx
            flip = (c1 & c2 & c3) | (~c1 & ~c2 & ~c3)
            s = np.where(flip, -s, s)
            j = i
        return s * np.sqrt(d)
    return f


def arc(cx, cy, r, t, a0, a1):
    a0r, a1r = np.radians(a0), np.radians(a1)
    span = (a1r - a0r) % (2 * np.pi)
    if span == 0:
        span = 2 * np.pi
    rg = ring(cx, cy, r, t)
    e0 = (cx + np.cos(a0r) * r, cy + np.sin(a0r) * r)
    e1 = (cx + np.cos(a0r + span) * r, cy + np.sin(a0r + span) * r)
    def f(X, Y):
        a = (np.arctan2(Y - cy, X - cx) - a0r) % (2 * np.pi)
        d0 = np.hypot(X - e0[0], Y - e0[1]) - t / 2
        d1 = np.hypot(X - e1[0], Y - e1[1]) - t / 2
        return np.where(a <= span, rg(X, Y), np.minimum(d0, d1))
    return f


def star(cx, cy, outer, inner, points=5, rot=-90):
    pts = []
    for i in range(points * 2):
        a = np.radians(rot + i * 180 / points)
        r = outer if i % 2 == 0 else inner
        pts.append((cx + np.cos(a) * r, cy + np.sin(a) * r))
    return poly(pts)


def union(*fs):
    def f(X, Y):
        d = fs[0](X, Y)
        for g in fs[1:]:
            d = np.minimum(d, g(X, Y))
        return d
    return f


def sub(a, *cuts):
    def f(X, Y):
        d = a(X, Y)
        for c in cuts:
            d = np.maximum(d, -c(X, Y))
        return d
    return f


def inter(a, b):
    return lambda X, Y: np.maximum(a(X, Y), b(X, Y))


def grow(a, r):
    return lambda X, Y: a(X, Y) - r


def outline(a, t):
    return lambda X, Y: np.abs(a(X, Y)) - t / 2


def rotate(a, cx, cy, deg):
    r = -np.radians(deg)
    cs, sn = np.cos(r), np.sin(r)
    def f(X, Y):
        dx, dy = X - cx, Y - cy
        return a(cx + dx * cs - dy * sn, cy + dx * sn + dy * cs)
    return f


def move(a, dx, dy):
    return lambda X, Y: a(X - dx, Y - dy)


def scale(a, cx, cy, s):
    return lambda X, Y: a(cx + (X - cx) / s, cy + (Y - cy) / s) * s


def below(y0):
    return lambda X, Y: y0 - Y


def above(y0):
    return lambda X, Y: Y - y0


def left_of(x0):
    return lambda X, Y: X - x0


def right_of(x0):
    return lambda X, Y: x0 - X
