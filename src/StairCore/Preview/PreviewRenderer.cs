using System;
using System.Collections.Generic;
using StairCore.Math3D;

namespace StairCore.Preview
{
    /// <summary>Bakis: yon (derece), buyutme ve kaydirma (piksel).</summary>
    public class PreviewCamera
    {
        public double Yaw = -55, Pitch = 25, Zoom = 1, PanX, PanY;

        public static PreviewCamera Iso() { return new PreviewCamera(); }
        public static PreviewCamera Side() { return new PreviewCamera { Yaw = -90, Pitch = 0 }; }
        public static PreviewCamera Plan() { return new PreviewCamera { Yaw = -90, Pitch = 90 }; }
    }

    /// <summary>Derinlik tamponlu yazilim cizici: ekran karti ve ek kutuphane istemez, Tekla penceresinde guvenle calisir.</summary>
    public static class PreviewRenderer
    {
        public const int Background = 0xF7F9FB;

        /// <summary>w*h adet 0xAARRGGBB piksel. smooth: iki kat cozunurlukte cizip kucultur.</summary>
        public static int[] Render(PreviewScene scene, PreviewCamera cam, int w, int h, bool smooth)
        {
            int k = smooth ? 2 : 1, W = w * k, H = h * k;
            var rgb = new int[W * H];
            var ids = new int[W * H];
            var zb = new float[W * H];
            for (int i = 0; i < rgb.Length; i++) { rgb[i] = Background; zb[i] = float.MinValue; }

            double yaw = cam.Yaw * Math.PI / 180.0, pitch = cam.Pitch * Math.PI / 180.0;
            // Kamera merdivene yaw yonunden bakar; right/up ekran eksenleri, back ekrandan disari
            var back = new Vector3(Math.Cos(yaw) * Math.Cos(pitch), Math.Sin(yaw) * Math.Cos(pitch), Math.Sin(pitch));
            var right = new Vector3(-Math.Sin(yaw), Math.Cos(yaw), 0);
            Vector3 up = Vector3.Cross(back, right);
            var light = (right * 0.35 + up * 0.5 + back * 0.8).Normalized();

            double x0 = double.MaxValue, x1 = double.MinValue, y0 = double.MaxValue, y1 = double.MinValue;
            foreach (PreviewScene.Face f in scene.Faces)
                foreach (Point3 p in f.P)
                {
                    double x = Dot(p, right), y = Dot(p, up);
                    if (x < x0) x0 = x; if (x > x1) x1 = x;
                    if (y < y0) y0 = y; if (y > y1) y1 = y;
                }
            if (scene.Faces.Count > 0)
            {
                double sc = Math.Min(W * 0.94 / Math.Max(1.0, x1 - x0), H * 0.94 / Math.Max(1.0, y1 - y0)) * Math.Max(0.05, cam.Zoom);
                double cx = 0.5 * (x0 + x1), cy = 0.5 * (y0 + y1);
                foreach (PreviewScene.Face f in scene.Faces)
                {
                    int n = f.P.Length;
                    var sx = new double[n]; var sy = new double[n]; var sz = new double[n];
                    for (int i = 0; i < n; i++)
                    {
                        sx[i] = W / 2.0 + (Dot(f.P[i], right) - cx) * sc + cam.PanX * k;
                        sy[i] = H / 2.0 - (Dot(f.P[i], up) - cy) * sc + cam.PanY * k;
                        sz[i] = Dot(f.P[i], back);
                    }
                    int col = Shade(f.Rgb, 0.55 + 0.45 * Math.Abs(Vector3.Dot(Normal(f.P), light)));
                    foreach (int[] t in Triangles(sx, sy))
                        Fill(sx, sy, sz, t, col, f.Id, W, H, rgb, ids, zb);
                }
                Edges(W, H, rgb, ids);
            }

            var res = new int[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int r = 0, g = 0, b = 0;
                    for (int j = 0; j < k; j++)
                        for (int i = 0; i < k; i++)
                        {
                            int c = rgb[(y * k + j) * W + x * k + i];
                            r += (c >> 16) & 255; g += (c >> 8) & 255; b += c & 255;
                        }
                    int q = k * k;
                    res[y * w + x] = unchecked((int)0xFF000000) | (r / q << 16) | (g / q << 8) | (b / q);
                }
            return res;
        }

        private static double Dot(Point3 p, Vector3 v) { return p.X * v.X + p.Y * v.Y + p.Z * v.Z; }

        private static Vector3 Normal(Point3[] p)
        {
            var n = new Vector3(0, 0, 0);
            for (int i = 1; i < p.Length - 1; i++) n = n + Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]);
            return n.Length < 1e-9 ? new Vector3(0, 0, 1) : n.Normalized();
        }

        private static int Shade(int c, double k)
        {
            return ((int)(((c >> 16) & 255) * k) << 16) | ((int)(((c >> 8) & 255) * k) << 8) | (int)((c & 255) * k);
        }

        private static void Edges(int w, int h, int[] rgb, int[] ids)
        {
            for (int y = h - 1; y >= 0; y--)
                for (int x = w - 1; x >= 0; x--)
                {
                    int i = y * w + x;
                    if ((x > 0 && ids[i - 1] != ids[i]) || (y > 0 && ids[i - w] != ids[i])) rgb[i] = Shade(rgb[i], 0.45);
                }
        }

        private static void Fill(double[] sx, double[] sy, double[] sz, int[] t, int col, int id, int w, int h, int[] rgb, int[] ids, float[] zb)
        {
            double ax = sx[t[0]], ay = sy[t[0]], bx = sx[t[1]], by = sy[t[1]], cx = sx[t[2]], cy = sy[t[2]];
            double d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy);
            if (Math.Abs(d) < 1e-6) return;
            int y0 = (int)Math.Max(0, Math.Ceiling(Math.Min(ay, Math.Min(by, cy)))), y1 = (int)Math.Min(h - 1, Math.Floor(Math.Max(ay, Math.Max(by, cy))));
            int x0 = (int)Math.Max(0, Math.Ceiling(Math.Min(ax, Math.Min(bx, cx)))), x1 = (int)Math.Min(w - 1, Math.Floor(Math.Max(ax, Math.Max(bx, cx))));
            double az = sz[t[0]], bz = sz[t[1]], cz = sz[t[2]];
            double ux = (by - cy) / d, vx = (cy - ay) / d;
            for (int y = y0; y <= y1; y++)
            {
                double u0 = (cx - bx) * (y - cy) / d, v0 = (ax - cx) * (y - cy) / d;
                for (int x = x0; x <= x1; x++)
                {
                    double u = u0 + ux * (x - cx), v = v0 + vx * (x - cx), q = 1 - u - v;
                    if (u < -1e-9 || v < -1e-9 || q < -1e-9) continue;
                    float z = (float)(u * az + v * bz + q * cz);
                    int i = y * w + x;
                    if (z <= zb[i]) continue;
                    zb[i] = z; rgb[i] = col; ids[i] = id;
                }
            }
        }

        /// <summary>Cokgeni ucgenlere ayirir (kulak kesme); icbukey yan sac konturlari icin gerekir.</summary>
        public static List<int[]> Triangles(double[] x, double[] y)
        {
            var res = new List<int[]>();
            int n = x.Length;
            double area = 0;
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; area += x[i] * y[j] - x[j] * y[i]; }
            if (Math.Abs(area) < 1e-6) return res;
            double s = area > 0 ? 1 : -1;
            var idx = new List<int>();
            for (int i = 0; i < n; i++) idx.Add(i);
            while (idx.Count > 3)
            {
                bool cut = false;
                for (int k = 0; k < idx.Count && !cut; k++)
                {
                    int a = idx[(k + idx.Count - 1) % idx.Count], b = idx[k], c = idx[(k + 1) % idx.Count];
                    double cr = Cross(x, y, a, b, c) * s;
                    if (cr <= 1e-9)
                    {
                        if (cr > -1e-9) { idx.RemoveAt(k); cut = true; } // dogru uzerindeki nokta
                        continue;
                    }
                    bool free = true;
                    foreach (int z in idx)
                        if (z != a && z != b && z != c && Cross(x, y, a, b, z) * s > 1e-9 && Cross(x, y, b, c, z) * s > 1e-9 && Cross(x, y, c, a, z) * s > 1e-9) { free = false; break; }
                    if (!free) continue;
                    res.Add(new[] { a, b, c });
                    idx.RemoveAt(k);
                    cut = true;
                }
                if (!cut) break;
            }
            for (int i = 1; i < idx.Count - 1; i++) res.Add(new[] { idx[0], idx[i], idx[i + 1] });
            return res;
        }

        private static double Cross(double[] x, double[] y, int a, int b, int c)
        {
            return (x[b] - x[a]) * (y[c] - y[a]) - (y[b] - y[a]) * (x[c] - x[a]);
        }
    }
}
