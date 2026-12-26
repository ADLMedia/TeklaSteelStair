using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines.Railing
{
    /// <summary>Dikmenin baglanabilecegi gercek bir parcanin dusey yan yuzu.</summary>
    internal class HostFace
    {
        public string Tag;
        public bool IsStringer;
        public bool IsHollow;              // kapali profil: civata sikilamaz, plaka kaynaklanir
        public double WebDepth;            // I kesitte flans ucundan govdeye; yan yuz yalniz flans uclaridir
        public double Flange;              // I kesitte flans kalinligi
        public Vector3 Normal;             // yuzun disa bakan yatay normali
        public Vector3 Along;              // yuz boyunca yatay yon
        public Point3 Origin;              // yuz uzerinde bir nokta
        public List<double[]> Outline = new List<double[]>(); // (t, z)

        /// <summary>t noktasinda yuzun en ustteki dolu dusey araligi.</summary>
        public bool ZRange(double t, out double lo, out double hi)
        {
            lo = hi = 0;
            var z = new List<double>();
            for (int i = 0; i < Outline.Count; i++)
            {
                double[] a = Outline[i], b = Outline[(i + 1) % Outline.Count];
                if ((a[0] <= t) == (b[0] <= t)) continue;
                z.Add(a[1] + (b[1] - a[1]) * (t - a[0]) / (b[0] - a[0]));
            }
            if (z.Count < 2) return false;
            z.Sort();
            hi = z[z.Count - 1]; lo = z[z.Count - 2];
            return hi - lo > 5.0;
        }

        /// <summary>[t0,t1] seridinin tamaminda dolu olan ortak dusey aralik.</summary>
        public bool ZRange(double t0, double t1, out double lo, out double hi)
        {
            lo = double.MinValue; hi = double.MaxValue;
            for (int k = 0; k <= 6; k++)
            {
                double a, b;
                if (!ZRange(t0 + (t1 - t0) * k / 6.0, out a, out b)) return false;
                lo = Math.Max(lo, a); hi = Math.Min(hi, b);
            }
            return hi - lo > 5.0;
        }
    }

    internal static class MountHosts
    {
        public static bool IsHollowProfile(string prof)
        {
            if (string.IsNullOrEmpty(prof)) return false;
            string s = prof.Trim().ToUpperInvariant();
            int i = 0;
            while (i < s.Length && (char.IsLetter(s[i]) || s[i] == '_')) i++;
            string k = s.Substring(0, i);
            if (k == "D" || k == "O") return s.IndexOf('*') > 0; // tek olculu D = dolu cubuk
            return k == "P" || k == "RHS" || k == "SHS" || k == "CHS" || k == "RO" || k == "PD" || k == "PIPE" || k == "CFRHS" || k == "CFSHS" || k == "CFCHS" || k == "RHS_";
        }

        public static List<HostFace> Collect(StairGeometryResult res)
        {
            var list = new List<HostFace>();
            foreach (ContourPlateSpec pl in res.Plates)
            {
                if (string.IsNullOrEmpty(pl.PartTag) || !pl.PartTag.StartsWith("STR_") || pl.Points.Count < 3) continue;
                Vector3 n = new Vector3(0, 0, 0);
                for (int i = 0; i < pl.Points.Count; i++)
                    n = n + Vector3.Cross(pl.Points[i] - pl.Points[0], pl.Points[(i + 1) % pl.Points.Count] - pl.Points[0]);
                if (n.Length < 1.0) continue;
                n = n.Normalized();
                if (Math.Abs(n.Z) > 0.01) continue;
                double lo = pl.DepthPosition == BeamDepth.Behind ? -pl.Thickness : (pl.DepthPosition == BeamDepth.Front ? 0.0 : -pl.Thickness / 2.0);
                foreach (int sgn in new[] { 1, -1 })
                {
                    Vector3 nn = n * sgn;
                    double off = sgn > 0 ? lo + pl.Thickness : -lo;
                    Point3 o = pl.Points[0] + nn * off;
                    Vector3 al = new Vector3(-nn.Y, nn.X, 0);
                    var f = new HostFace { Tag = pl.PartTag, IsStringer = true, Normal = nn, Along = al, Origin = o };
                    foreach (Point3 q in pl.Points) f.Outline.Add(new[] { Dot(q - o, al), q.Z });
                    list.Add(f);
                }
            }

            foreach (BeamSpec b in res.Beams)
            {
                bool str = b.Role == BeamRole.Stringer;
                bool frame = b.Role == BeamRole.TreadLeft || b.Role == BeamRole.TreadRight || b.Role == BeamRole.TreadFront || b.Role == BeamRole.TreadBack
                    || b.Role == BeamRole.LandingLeft || b.Role == BeamRole.LandingRight || b.Role == BeamRole.LandingFront || b.Role == BeamRole.LandingBack
                    || (b.Role == BeamRole.Generic && b.TreadIndex >= 0 && b.AssemblyGroup != null && b.AssemblyGroup.StartsWith("TREAD_"));
                if (!str && !frame) continue;
                Vector3 d = (b.End - b.Start).Normalized();
                Vector3 l = new Vector3(-d.Y, d.X, 0);
                if (l.Length < 0.05) continue;
                l = l.Normalized();
                Vector3 u = Vector3.Cross(d, l);
                double h, w;
                RailingHelpers.VerticalAndSide(b.Profile, b.Rotation, out h, out w);
                double rh, rb, web = 0, flange = 0;
                bool iSection = str && (b.Rotation == ProfileRotation.Top || b.Rotation == ProfileRotation.Below)
                    && (b.Profile.Trim().ToUpperInvariant().StartsWith("IPE") || b.Profile.Trim().ToUpperInvariant().StartsWith("HE"))
                    && ProfileDimensionParser.TryRolled(b.Profile, out rh, out rb, out web, out flange);
                double cu = b.DepthPosition == BeamDepth.Behind ? -h / 2.0 : (b.DepthPosition == BeamDepth.Front ? h / 2.0 : 0.0);
                double cl = b.PlanePosition == BeamPlane.Left ? w / 2.0 : (b.PlanePosition == BeamPlane.Right ? -w / 2.0 : 0.0);
                foreach (int sgn in new[] { 1, -1 })
                {
                    Vector3 nn = l * sgn, al = new Vector3(-nn.Y, nn.X, 0);
                    Vector3 side = l * (cl + sgn * w / 2.0);
                    Point3 o = b.Start + side;
                    var f = new HostFace { Tag = b.PartTag, IsStringer = str, IsHollow = IsHollowProfile(b.Profile) || iSection, WebDepth = iSection ? (w - web) / 2.0 : 0.0, Flange = iSection ? flange : 0.0, Normal = nn, Along = al, Origin = o };
                    foreach (int k in new[] { 0, 1, 2, 3 })
                    {
                        bool atEnd = k == 1 || k == 2;
                        Vector3 up = u * (cu + (k < 2 ? -h / 2.0 : h / 2.0));
                        Point3 q = (atEnd ? b.End : b.Start) + side + up;
                        PlaneSpec fit = atEnd ? b.EndFitting : b.StartFitting;
                        if (fit != null)
                        {
                            Vector3 fn = Vector3.Cross(fit.AxisX, fit.AxisY);
                            double c = Dot(fn, d);
                            if (Math.Abs(c) > 0.05) q = q + d * (Dot(fit.Origin - q, fn) / c);
                        }
                        f.Outline.Add(new[] { Dot(q - o, al), q.Z });
                    }
                    list.Add(f);
                }
            }
            return list;
        }

        public static double Dot(Vector3 a, Vector3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }

        /// <summary>
        /// Dikme ekseninin (P) arkasinda, disa bakan en uygun yuz. gap: eksenden yuze yatay mesafe, t: P'nin yuz uzerindeki yeri.
        /// </summary>
        public static HostFace Find(List<HostFace> hosts, Point3 P, Vector3 outN, bool preferStringer, double halfWidth, double minGap, double maxGap, out double gap, out double t)
        {
            HostFace best = null; gap = 0; t = 0;
            double bestScore = double.MaxValue;
            foreach (HostFace f in hosts)
            {
                if (Dot(f.Normal, outN) < 0.999) continue;
                double g = Dot(P - f.Origin, f.Normal);
                if (g < minGap - 1.0 || g > maxGap) continue;
                double tt = Dot(P - f.Origin, f.Along), lo, hi;
                if (!f.ZRange(tt - halfWidth, tt + halfWidth, out lo, out hi)) continue;
                if (hi > P.Z + 400.0 || hi < P.Z - 700.0) continue; // baska kattaki parca
                double score = g + (f.IsStringer == preferStringer ? 0.0 : 1000.0) + Math.Abs(hi - P.Z) * 0.01;
                if (score < bestScore) { bestScore = score; best = f; gap = g; t = tt; }
            }
            return best;
        }
    }
}
