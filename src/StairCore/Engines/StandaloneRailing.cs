using System;
using System.Collections.Generic;
using StairCore.Engines.Railing;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines
{
    /// <summary>Merdivensiz korkuluk: platform, balkon, bosluk veya rampa kenari boyunca secilen noktalardan.</summary>
    public class RailingRunInput
    {
        public List<Point3> Points = new List<Point3>(); // doseme ust kenari, secim sirasiyla
        public bool FloorOnLeft = true;                  // doseme, secim yonunun solunda mi
        public bool Closed;                              // son noktadan ilk noktaya donulsun
        public bool WallHandrailOnly;                    // noktalar duvar yuzunde; yalniz kupeste
        public double EdgeDepth = 200.0;                 // yandan baglantida kenar kirisinin/dosemenin yuksekligi
        public double FloorFinish = 0.0;                 // sonradan gelecek kaplama: yukseklikler bunun ustunden olculur
    }

    public static class StandaloneRailing
    {
        private const double MaxSlope = 1.2; // ~50 derece

        public static StairGeometryResult Build(StairParameters source, RailingRunInput input)
        {
            var res = new StairGeometryResult();
            List<Point3> pts = Clean(input.Points);
            bool closed = input.Closed;
            if (pts.Count > 3 && pts[0].DistanceTo(pts[pts.Count - 1]) < 10.0) { closed = true; pts.RemoveAt(pts.Count - 1); }
            if (pts.Count < 2) { res.Errors.Add("Korkuluk için birbirinden farklı en az iki nokta seçin."); return res; }
            if (closed && pts.Count < 3) { closed = false; res.Warnings.Add("Kapalı hat için en az üç nokta gerekir; korkuluk açık kuruldu."); }

            for (int i = 0; i < pts.Count - (closed ? 0 : 1); i++)
            {
                Point3 a = pts[i], b = pts[(i + 1) % pts.Count];
                double run = Flat(b - a).Length;
                if (run < 200.0) { res.Errors.Add("Seçilen noktalardan ikisi arası 200 mm'den kısa; korkuluk kurulamaz."); return res; }
                if (Math.Abs(b.Z - a.Z) / run > MaxSlope) { res.Errors.Add("Seçilen hat 50 dereceden dik; korkuluk yatay veya eğimli kenar içindir."); return res; }
            }
            for (int i = closed ? 0 : 1; i < pts.Count - (closed ? 0 : 1); i++)
            {
                Vector3 u = Flat(pts[i] - pts[(i + pts.Count - 1) % pts.Count]).Normalized(), v = Flat(pts[(i + 1) % pts.Count] - pts[i]).Normalized();
                if (Vector3.Dot(u, v) < -0.77) { res.Errors.Add("Hat bir köşede 40 dereceden dar dönüyor; o köşeyi iki ayrı korkulukla kurun."); return res; }
            }

            StairParameters p = Prepare(source, pts, closed);
            if (closed) pts = StartMidway(pts);
            int side = input.FloorOnLeft ? -1 : 1;

            double slope = 0;
            for (int i = 1; i < pts.Count; i++) slope = Math.Max(slope, Math.Abs(pts[i].Z - pts[i - 1].Z) / Flat(pts[i] - pts[i - 1]).Length);
            // Rampada duz yerle ayni yukseklik; ayri yukseklik yalniz merdiven egiminde anlamlidir
            if (slope < 0.36) p.RailingFlightHeight = p.RailingLandingHeight;
            var plan = new StairLayoutPlan { RiserInfo = new RiserResult { RiserHeight = slope * 280.0, ActualGoing = 280.0 } };
            res.TotalRun = 0;
            for (int i = 1; i < pts.Count; i++) res.TotalRun += pts[i].DistanceTo(pts[i - 1]);

            RailingEngine.GenerateRun(p, plan, pts, side, closed, input, res);
            return res;
        }

        private static Vector3 Flat(Vector3 v) { return new Vector3(v.X, v.Y, 0); }

        private static List<Point3> Clean(List<Point3> src)
        {
            var o = new List<Point3>();
            foreach (Point3 q in src) if (o.Count == 0 || o[o.Count - 1].DistanceTo(q) > 1.0) o.Add(q);
            return o;
        }

        /// <summary>Korkuluk ayarlarinin kopyasi; merdivene ozel secimler notr hale gelir.</summary>
        private static StairParameters Prepare(StairParameters src, List<Point3> pts, bool closed)
        {
            StairParameters p = src.Copy();
            p.StringerType = StringerType.Dualcoque;
            p.StairWidth = 0; p.TreadNosing = 0;
            p.RailingAssemblyMode = RailingAssemblyMode.IndependentAssembly;
            p.RailingLandingMount = RailingLandingMountType.SameAsFlight;
            if (p.RailingMountType == RailingMountType.AutoByStringer) p.RailingMountType = RailingMountType.TopBasePlate;
            if (p.RailingMountType == RailingMountType.TreadSideMounted) p.RailingMountType = RailingMountType.SideWelded;
            if (p.RailingPostSpacingMode == RailingPostSpacingMode.EveryNTreads) p.RailingPostSpacingMode = RailingPostSpacingMode.MaxSpacingEqual;
            if (closed)
            {
                p.RailingStartOffset = p.RailingEndOffset = 0;
                p.RailingStartEndStyle = p.RailingTopEndStyle = RailingEndStyle.StraightCut;
                p.RailingEndCapsEnabled = false;
            }
            return p;
        }

        /// <summary>Kapali hat en uzun kenarin ortasindan baslar: ek yeri kosede degil bir dikmenin ustunde kalir.</summary>
        private static List<Point3> StartMidway(List<Point3> pts)
        {
            int n = pts.Count, best = 0; double len = -1;
            for (int i = 0; i < n; i++)
            {
                Point3 a = pts[i], b = pts[(i + 1) % n];
                double l = a.DistanceTo(b) - (Math.Abs(a.Z - b.Z) > 1.0 ? 1e6 : 0.0);
                if (len < 0 && l > len || l > len) { len = l; best = i; }
            }
            Point3 mid = pts[best] + (pts[(best + 1) % n] - pts[best]) * 0.5;
            var o = new List<Point3> { mid };
            for (int k = 1; k <= n; k++) o.Add(pts[(best + k) % n]);
            o.Add(mid);
            return o;
        }
    }
}
