// A small anti-aliased rasteriser built on signed distance functions.
// All art in the game (icons, dice, tokens, board, trophy...) is drawn with it at start-up,
// so the project carries no image files and stays sharp on every screen.
// Coordinates are in pixels with y pointing down, like SVG.
using System;
using UnityEngine;

namespace Ludo
{
    /// <summary>Signed distance in pixels: negative inside the shape.</summary>
    public delegate float Sdf(float x, float y);

    public sealed class Raster
    {
        public readonly int W, H;
        readonly Color[] px; // straight alpha, row 0 = top

        public Raster(int w, int h)
        {
            W = w;
            H = h;
            px = new Color[w * h];
        }

        /// <summary>Fills a shape. bounds: x0,y0,x1,y1 limits the work (use the shape's box plus a pixel).</summary>
        public void Fill(Sdf sdf, Color c, float x0 = 0, float y0 = 0, float x1 = -1, float y1 = -1, float soft = 1f)
        {
            Paint(sdf, (x, y) => c, x0, y0, x1, y1, soft);
        }

        /// <summary>Fills a shape with a vertical gradient between yTop and yBottom.</summary>
        public void FillV(Sdf sdf, Color top, Color bottom, float yTop, float yBottom,
            float x0 = 0, float y0 = 0, float x1 = -1, float y1 = -1, float soft = 1f)
        {
            float span = Mathf.Max(1f, yBottom - yTop);
            Paint(sdf, (x, y) => Color.Lerp(top, bottom, Mathf.Clamp01((y - yTop) / span)), x0, y0, x1, y1, soft);
        }

        /// <summary>Fills a shape with a radial gradient.</summary>
        public void FillRadial(Sdf sdf, Color inner, Color outer, float cx, float cy, float radius,
            float x0 = 0, float y0 = 0, float x1 = -1, float y1 = -1, float soft = 1f)
        {
            Paint(sdf, (x, y) =>
            {
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / Mathf.Max(1f, radius);
                return Color.Lerp(inner, outer, Mathf.Clamp01(d));
            }, x0, y0, x1, y1, soft);
        }

        /// <summary>A soft blurred copy of a shape (drop shadows, glows). blur is the fade width in pixels.</summary>
        public void Glow(Sdf sdf, Color c, float blur, float x0 = 0, float y0 = 0, float x1 = -1, float y1 = -1)
        {
            ClampBox(ref x0, ref y0, ref x1, ref y1);
            for (int y = (int)y0; y < (int)y1; y++)
            for (int x = (int)x0; x < (int)x1; x++)
            {
                float d = sdf(x + 0.5f, y + 0.5f);
                float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d + blur * 0.2f) / blur));
                if (a <= 0f) continue;
                Blend(x, y, c, a);
            }
        }

        /// <summary>Removes coverage (cut-outs).</summary>
        public void Erase(Sdf sdf, float x0 = 0, float y0 = 0, float x1 = -1, float y1 = -1, float soft = 1f)
        {
            ClampBox(ref x0, ref y0, ref x1, ref y1);
            for (int y = (int)y0; y < (int)y1; y++)
            for (int x = (int)x0; x < (int)x1; x++)
            {
                float cov = Mathf.Clamp01(0.5f - sdf(x + 0.5f, y + 0.5f) / soft);
                if (cov <= 0f) continue;
                int i = y * W + x;
                var p = px[i];
                p.a *= 1f - cov;
                px[i] = p;
            }
        }

        void Paint(Sdf sdf, Func<float, float, Color> color, float x0, float y0, float x1, float y1, float soft)
        {
            ClampBox(ref x0, ref y0, ref x1, ref y1);
            for (int y = (int)y0; y < (int)y1; y++)
            for (int x = (int)x0; x < (int)x1; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float cov = Mathf.Clamp01(0.5f - sdf(fx, fy) / soft);
                if (cov <= 0f) continue;
                var c = color(fx, fy);
                Blend(x, y, c, cov * c.a);
            }
        }

        void ClampBox(ref float x0, ref float y0, ref float x1, ref float y1)
        {
            if (x1 < 0) x1 = W;
            if (y1 < 0) y1 = H;
            x0 = Mathf.Clamp(Mathf.Floor(x0), 0, W);
            y0 = Mathf.Clamp(Mathf.Floor(y0), 0, H);
            x1 = Mathf.Clamp(Mathf.Ceil(x1), 0, W);
            y1 = Mathf.Clamp(Mathf.Ceil(y1), 0, H);
        }

        void Blend(int x, int y, Color c, float a)
        {
            int i = y * W + x;
            var d = px[i];
            float outA = a + d.a * (1f - a);
            if (outA <= 0.0001f) { px[i] = new Color(0, 0, 0, 0); return; }
            float r = (c.r * a + d.r * d.a * (1f - a)) / outA;
            float g = (c.g * a + d.g * d.a * (1f - a)) / outA;
            float b = (c.b * a + d.b * d.a * (1f - a)) / outA;
            px[i] = new Color(r, g, b, outA);
        }

        /// <summary>Copies colour into fully transparent pixels next to drawn ones (alpha stays 0).</summary>
        void Bleed()
        {
            var src = (Color[])px.Clone();
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (src[i].a > 0f) continue;
                float r = 0, g = 0, b = 0;
                int n = 0;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                    var q = src[ny * W + nx];
                    if (q.a <= 0f && !(q.r > 0f || q.g > 0f || q.b > 0f)) continue;
                    r += q.r; g += q.g; b += q.b; n++;
                }
                if (n > 0) px[i] = new Color(r / n, g / n, b / n, 0f);
            }
        }

        public Texture2D ToTexture(string name = "art", bool mipmaps = false)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, mipmaps);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Bleed();
            Bleed();
            var flipped = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                int src = y * W, dst = (H - 1 - y) * W;
                for (int x = 0; x < W; x++)
                {
                    var p = px[src + x];
                    // Bleed colour into transparent pixels so bilinear filtering has no dark fringe.
                    flipped[dst + x] = new Color32(
                        (byte)(Mathf.Clamp01(p.r) * 255f), (byte)(Mathf.Clamp01(p.g) * 255f),
                        (byte)(Mathf.Clamp01(p.b) * 255f), (byte)(Mathf.Clamp01(p.a) * 255f));
                }
            }
            tex.SetPixels32(flipped);
            tex.Apply(mipmaps, true);
            return tex;
        }
    }

    /// <summary>Signed distance shapes. All sizes in pixels.</summary>
    public static class Shape
    {
        public static Sdf Circle(float cx, float cy, float r)
            => (x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

        public static Sdf Ellipse(float cx, float cy, float rx, float ry)
        {
            float m = Mathf.Min(rx, ry);
            return (x, y) =>
            {
                float dx = (x - cx) / rx, dy = (y - cy) / ry;
                return (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * m;
            };
        }

        public static Sdf Ring(float cx, float cy, float r, float thickness)
            => (x, y) => Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r) - thickness * 0.5f;

        /// <summary>Box centred on (cx, cy) with half sizes hw, hh and corner radius r.</summary>
        public static Sdf Box(float cx, float cy, float hw, float hh, float r = 0f)
        {
            r = Mathf.Min(r, Mathf.Min(hw, hh));
            return (x, y) =>
            {
                float qx = Mathf.Abs(x - cx) - hw + r;
                float qy = Mathf.Abs(y - cy) - hh + r;
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
            };
        }

        /// <summary>Box from corners (x0, y0) to (x1, y1).</summary>
        public static Sdf Rect(float x0, float y0, float x1, float y1, float r = 0f)
            => Box((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (x1 - x0) * 0.5f, (y1 - y0) * 0.5f, r);

        /// <summary>A thick line with round ends.</summary>
        public static Sdf Line(float ax, float ay, float bx, float by, float thickness)
        {
            float r = thickness * 0.5f;
            return (x, y) =>
            {
                float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
                float len2 = bax * bax + bay * bay;
                float h = len2 > 0 ? Mathf.Clamp01((pax * bax + pay * bay) / len2) : 0f;
                float dx = pax - bax * h, dy = pay - bay * h;
                return Mathf.Sqrt(dx * dx + dy * dy) - r;
            };
        }

        /// <summary>Any polygon, convex or not.</summary>
        public static Sdf Poly(params Vector2[] v)
        {
            int n = v.Length;
            return (x, y) =>
            {
                float px = x - v[0].x, py = y - v[0].y;
                float d = px * px + py * py;
                float s = 1f;
                for (int i = 0, j = n - 1; i < n; j = i, i++)
                {
                    float ex = v[j].x - v[i].x, ey = v[j].y - v[i].y;
                    float wx = x - v[i].x, wy = y - v[i].y;
                    float ee = ex * ex + ey * ey;
                    float h = ee > 0 ? Mathf.Clamp01((wx * ex + wy * ey) / ee) : 0f;
                    float bx = wx - ex * h, by = wy - ey * h;
                    d = Mathf.Min(d, bx * bx + by * by);
                    bool c1 = y >= v[i].y, c2 = y < v[j].y, c3 = ex * wy > ey * wx;
                    if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
                }
                return s * Mathf.Sqrt(d);
            };
        }

        /// <summary>Polygon from a flat list of x, y pairs, scaled and offset.</summary>
        public static Sdf PolyXY(float scale, float ox, float oy, params float[] xy)
        {
            var pts = new Vector2[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(ox + xy[2 * i] * scale, oy + xy[2 * i + 1] * scale);
            return Poly(pts);
        }

        /// <summary>Part of a ring between two angles in degrees (0 = right, 90 = down).</summary>
        public static Sdf Arc(float cx, float cy, float r, float thickness, float fromDeg, float toDeg)
        {
            float a0 = fromDeg * Mathf.Deg2Rad, a1 = toDeg * Mathf.Deg2Rad;
            float span = a1 - a0;
            while (span < 0) span += Mathf.PI * 2f;
            var ring = Ring(cx, cy, r, thickness);
            float ex0 = cx + Mathf.Cos(a0) * r, ey0 = cy + Mathf.Sin(a0) * r;
            float ex1 = cx + Mathf.Cos(a0 + span) * r, ey1 = cy + Mathf.Sin(a0 + span) * r;
            float half = thickness * 0.5f;
            return (x, y) =>
            {
                float a = Mathf.Atan2(y - cy, x - cx) - a0;
                while (a < 0) a += Mathf.PI * 2f;
                while (a >= Mathf.PI * 2f) a -= Mathf.PI * 2f;
                if (a <= span) return ring(x, y);
                float d0 = Mathf.Sqrt((x - ex0) * (x - ex0) + (y - ey0) * (y - ey0)) - half;
                float d1 = Mathf.Sqrt((x - ex1) * (x - ex1) + (y - ey1) * (y - ey1)) - half;
                return Mathf.Min(d0, d1);
            };
        }

        /// <summary>A star with the given number of points.</summary>
        public static Sdf Star(float cx, float cy, float outer, float inner, int points = 5, float rotationDeg = -90f)
        {
            var v = new Vector2[points * 2];
            for (int i = 0; i < v.Length; i++)
            {
                float a = (rotationDeg + i * 180f / points) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? outer : inner;
                v[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            return Poly(v);
        }

        public static Sdf Union(params Sdf[] s)
        {
            return (x, y) =>
            {
                float d = float.MaxValue;
                for (int i = 0; i < s.Length; i++) d = Mathf.Min(d, s[i](x, y));
                return d;
            };
        }

        public static Sdf Subtract(Sdf a, params Sdf[] cut)
        {
            return (x, y) =>
            {
                float d = a(x, y);
                for (int i = 0; i < cut.Length; i++) d = Mathf.Max(d, -cut[i](x, y));
                return d;
            };
        }

        public static Sdf Intersect(Sdf a, Sdf b) => (x, y) => Mathf.Max(a(x, y), b(x, y));

        /// <summary>Grows (positive) or shrinks a shape, which also rounds its corners.</summary>
        public static Sdf Grow(Sdf a, float amount) => (x, y) => a(x, y) - amount;

        /// <summary>Only the outline of a shape.</summary>
        public static Sdf Outline(Sdf a, float thickness) => (x, y) => Mathf.Abs(a(x, y)) - thickness * 0.5f;

        public static Sdf Rotate(Sdf a, float cx, float cy, float degrees)
        {
            float rad = -degrees * Mathf.Deg2Rad;
            float cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            return (x, y) =>
            {
                float dx = x - cx, dy = y - cy;
                return a(cx + dx * cs - dy * sn, cy + dx * sn + dy * cs);
            };
        }

        public static Sdf Move(Sdf a, float dx, float dy) => (x, y) => a(x - dx, y - dy);

        /// <summary>Scales a shape about a point (the distance is scaled too).</summary>
        public static Sdf Scale(Sdf a, float cx, float cy, float s) => (x, y) => a(cx + (x - cx) / s, cy + (y - cy) / s) * s;

        /// <summary>Half plane: everything with y below (greater than) the given line.</summary>
        public static Sdf Below(float yLine) => (x, y) => yLine - y;

        public static Sdf Above(float yLine) => (x, y) => y - yLine;
    }
}
