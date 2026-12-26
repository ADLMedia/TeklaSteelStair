using System;
using System.Collections.Generic;
using StairCore.Engines;
using StairCore.Engines.Railing;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Preview
{
    /// <summary>Hesaplanan parcalarin pencerede cizilecek yuzleri. Tekla'ya giden ayni sonuctan uretilir.</summary>
    public class PreviewScene
    {
        internal class Face
        {
            public Point3[] P;
            public int Rgb;
            public int Id; // ayni numarali komsu yuzler arasina kenar cizgisi cizilmez
        }

        internal readonly List<Face> Faces = new List<Face>();
        private int _id;

        private const int Stringer = 0x3F6AAE, Tread = 0xB4B4BA, Plate = 0x7289AE, Post = 0xD23F33, Handrail = 0xEE9620,
            Rail = 0xF2C84B, Baluster = 0x7F52B0, Mount = 0x22965A, Panel = 0x5DB8D2, Kick = 0x8B5A35, Frame = 0x666666, Column = 0x4F5B6B, Slab = 0xDEDCD6;

        public bool IsEmpty { get { return Faces.Count == 0; } }

        public static PreviewScene Build(StairGeometryResult r, double stairWidth)
        {
            var s = new PreviewScene();
            foreach (BeamSpec b in r.Beams) s.AddBeam(b);
            foreach (ContourPlateSpec p in r.Plates) s.AddPlate(p);
            foreach (PolyBeamSpec p in r.PolyBeams) s.AddPolyBeam(p);
            if (s.Faces.Count > 0) s.AddSlab(stairWidth);
            return s;
        }

        /// <summary>Merdivensiz korkuluk; doseme, secilen kenar boyunca 450 mm'lik serit olarak gosterilir.</summary>
        public static PreviewScene BuildRailing(StairGeometryResult r, RailingRunInput input)
        {
            var s = new PreviewScene();
            foreach (BeamSpec b in r.Beams) s.AddBeam(b);
            foreach (ContourPlateSpec p in r.Plates) s.AddPlate(p);
            foreach (PolyBeamSpec p in r.PolyBeams) s.AddPolyBeam(p);
            if (s.Faces.Count == 0) return s;
            var e = new List<Point3>(input.Points);
            if (input.Closed && e.Count > 2) e.Add(e[0]);
            int side = input.FloorOnLeft ? 1 : -1; // iceri
            for (int i = 0; i < e.Count - 1; i++)
            {
                var top = new[] { e[i], e[i + 1], Inner(e, i + 1, side, input.Closed), Inner(e, i, side, input.Closed) };
                var bot = new Point3[4];
                double depth = Math.Max(20.0, input.EdgeDepth);
                for (int k = 0; k < 4; k++) { bot[k] = new Point3(top[k].X, top[k].Y, top[k].Z - depth); top[k] = new Point3(top[k].X, top[k].Y, top[k].Z - 1.0); }
                s.Prism(bot, top, Slab, false);
            }
            return s;
        }

        /// <summary>Kosede iki kenarin icerdeki paralellerinin kesistigi nokta.</summary>
        private static Point3 Inner(List<Point3> e, int i, int side, bool closed)
        {
            int last = e.Count - 1;
            bool first = i == 0, end = i == last;
            Vector3 b = !end ? RailPathBuilder.Outward(e[i], e[i + 1], side) : (closed ? RailPathBuilder.Outward(e[0], e[1], side) : RailPathBuilder.Outward(e[last - 1], e[last], side));
            Vector3 a = !first ? RailPathBuilder.Outward(e[i - 1], e[i], side) : (closed ? RailPathBuilder.Outward(e[last - 1], e[last], side) : b);
            return e[i] + (a + b) * (450.0 / Math.Max(0.25, 1.0 + Vector3.Dot(a, b)));
        }

        private static int ColorOf(BeamRole role)
        {
            switch (role)
            {
                case BeamRole.Stringer: return Stringer;
                case BeamRole.Pedestal: return Plate;
                case BeamRole.RailingPost: return Post;
                case BeamRole.RailingHandrail: return Handrail;
                case BeamRole.RailingMidRail:
                case BeamRole.RailingBottomRail: return Rail;
                case BeamRole.RailingGrabRail: return Handrail;
                case BeamRole.RailingBaluster: return Baluster;
                case BeamRole.RailingBracket: return Mount;
                case BeamRole.RailingPanelFrame: return Frame;
                default: return Tread;
            }
        }

        private static int ColorOf(ContourPlateSpec p)
        {
            string tag = p.PartTag ?? "", grp = p.AssemblyGroup ?? "";
            if (tag.StartsWith("STR_")) return Stringer;
            if (tag.StartsWith("CVR_")) return Tread;
            if (tag.StartsWith("RL_")) return Mount;
            if (!grp.StartsWith("RAILING_")) return Plate;
            double longest = 0;
            for (int i = 0; i < p.Points.Count; i++) longest = Math.Max(longest, p.Points[i].DistanceTo(p.Points[(i + 1) % p.Points.Count]));
            if (longest < 250.0) return Mount;
            var n = new Vector3(0, 0, 0);
            for (int i = 1; i < p.Points.Count - 1; i++) n = n + Vector3.Cross(p.Points[i] - p.Points[0], p.Points[i + 1] - p.Points[0]);
            return n.Length / 2.0 / longest < 220.0 ? Kick : Panel; // dar serit = tekmelik, genis alan = panel
        }

        private void Add(IEnumerable<Point3> pts, int rgb, int id)
        {
            Faces.Add(new Face { P = new List<Point3>(pts).ToArray(), Rgb = rgb, Id = id });
        }

        /// <summary>Iki paralel kapak ve aralarindaki yan yuzler.</summary>
        private void Prism(Point3[] a, Point3[] b, int rgb, bool smooth)
        {
            int side = ++_id;
            Add(a, rgb, ++_id);
            Add(b, rgb, ++_id);
            for (int i = 0; i < a.Length; i++)
            {
                int j = (i + 1) % a.Length;
                Add(new[] { a[i], a[j], b[j], b[i] }, rgb, smooth ? side : ++_id);
            }
        }

        private static Point3[] Section(Point3 at, Vector3 u, Vector3 l, double h, double w, double cu, double cl, bool round)
        {
            int n = round ? 10 : 4;
            var v = new Point3[n];
            for (int i = 0; i < n; i++)
            {
                double t = round ? 2.0 * Math.PI * i / n : 0;
                double x = round ? Math.Cos(t) : (i == 0 || i == 1 ? -1 : 1), y = round ? Math.Sin(t) : (i == 1 || i == 2 ? 1 : -1);
                v[i] = at + u * (cu + x * h / 2.0) + l * (cl + y * w / 2.0);
            }
            return v;
        }

        private static void CutAt(Point3[] v, Vector3 d, PlaneSpec f)
        {
            if (f == null) return;
            Vector3 n = Vector3.Cross(f.AxisX, f.AxisY);
            double k = Vector3.Dot(n, d);
            if (Math.Abs(k) < 1e-4) return;
            for (int i = 0; i < v.Length; i++) v[i] = v[i] + d * (Vector3.Dot(f.Origin - v[i], n) / k);
        }

        private void AddBeam(BeamSpec b)
        {
            if (b.Start.DistanceTo(b.End) < 1.0) return;
            Vector3 d = (b.End - b.Start).Normalized(), l = new Vector3(-d.Y, d.X, 0), u;
            double h, w;
            RailingHelpers.VerticalAndSide(b.Profile, b.Rotation, out h, out w);
            if (l.Length < 0.03)
            {
                l = new Vector3(0, 1, 0); u = new Vector3(1, 0, 0);
                if (b.CheckExtent > 0.0)
                {
                    double pa, pb;
                    ProfileDimensionParser.Parse(b.Profile, out pa, out pb);
                    u = b.CheckDir; l = Vector3.Cross(d, u);
                    h = b.CheckExtent; w = Math.Abs(pa - h) < 0.1 ? pb : pa;
                }
            }
            else { l = l.Normalized(); u = Vector3.Cross(d, l); }
            double cu = b.DepthPosition == BeamDepth.Behind ? -h / 2.0 : (b.DepthPosition == BeamDepth.Front ? h / 2.0 : 0.0);
            double cl = b.PlanePosition == BeamPlane.Left ? w / 2.0 : (b.PlanePosition == BeamPlane.Right ? -w / 2.0 : 0.0);
            bool round = RailingHelpers.IsRound(b.Profile);
            Point3[] s = Section(b.Start, u, l, h, w, cu, cl, round), e = Section(b.End, u, l, h, w, cu, cl, round);
            CutAt(s, d, b.StartFitting ?? b.StartCutPlane);
            CutAt(e, d, b.EndFitting ?? b.EndCutPlane);
            Prism(s, e, b.Role == BeamRole.Generic && !(b.AssemblyGroup ?? "").StartsWith("TREAD_") ? Column : ColorOf(b.Role), round);
        }

        private void AddPlate(ContourPlateSpec p)
        {
            if (p.Points.Count < 3) return;
            var n = new Vector3(0, 0, 0);
            for (int i = 0; i < p.Points.Count; i++)
                n = n + Vector3.Cross(p.Points[i] - p.Points[0], p.Points[(i + 1) % p.Points.Count] - p.Points[0]);
            if (n.Length < 1.0) return;
            n = n.Normalized();
            if (n.Z < -0.9) n = n * -1.0;
            double lo = p.DepthPosition == BeamDepth.Behind ? -p.Thickness : (p.DepthPosition == BeamDepth.Front ? 0.0 : -p.Thickness / 2.0);
            var a = new Point3[p.Points.Count];
            var b = new Point3[p.Points.Count];
            for (int i = 0; i < a.Length; i++) { a[i] = p.Points[i] + n * lo; b[i] = p.Points[i] + n * (lo + p.Thickness); }
            Prism(a, b, ColorOf(p), false);
        }

        private void AddPolyBeam(PolyBeamSpec p)
        {
            double h, w;
            ProfileDimensionParser.Parse(p.Profile, out h, out w);
            string k = (p.Profile ?? "").Trim().ToUpperInvariant();
            bool plate = k.StartsWith("PL") || k.StartsWith("BPL") || k.StartsWith("FL");
            bool round = RailingHelpers.IsRound(p.Profile), rail = (p.AssemblyGroup ?? "").StartsWith("RAILING_") || round;
            var plane = new Vector3(0, 0, 0);
            for (int i = 1; i < p.Points.Count - 1; i++)
                plane = plane + Vector3.Cross(p.Points[i].Point - p.Points[i - 1].Point, p.Points[i + 1].Point - p.Points[i].Point);
            for (int i = 0; i < p.Points.Count - 1; i++)
            {
                Point3 a = p.Points[i].Point, b = p.Points[i + 1].Point;
                if (a.DistanceTo(b) < 1.0) continue;
                Vector3 d = (b - a).Normalized(), l;
                double hh = h, ww = w;
                if (plate && !rail && plane.Length > 1.0) { l = plane.Normalized(); hh = Math.Min(h, w); ww = Math.Max(h, w); }
                else
                {
                    l = new Vector3(-d.Y, d.X, 0);
                    l = l.Length < 0.03 ? new Vector3(0, 1, 0) : l.Normalized();
                }
                Vector3 u = Vector3.Cross(d, l);
                Prism(Section(a, u, l, hh, ww, 0, 0, round), Section(b, u, l, hh, ww, 0, 0, round), rail ? Handrail : Tread, round);
            }
        }

        /// <summary>Alt dosemenin merdiven onundeki parcasi: limonun nereye bastigi gorulsun.</summary>
        private void AddSlab(double width)
        {
            double y = width / 2.0 + 250.0;
            var a = new[] { new Point3(-700, -y, -100), new Point3(500, -y, -100), new Point3(500, y, -100), new Point3(-700, y, -100) };
            var b = new Point3[4];
            for (int i = 0; i < 4; i++) b[i] = new Point3(a[i].X, a[i].Y, -1.0);
            Prism(a, b, Slab, false);
        }
    }
}
