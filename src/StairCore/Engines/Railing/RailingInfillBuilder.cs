using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines.Railing
{
    /// <summary>Dolgu: parmaklik, basamaga dikilen parmaklik, kaset panel, cam panel ve tekmelik.</summary>
    internal static class RailingInfillBuilder
    {
        private static readonly Vector3 Up = new Vector3(0, 0, 1);

        public static void Emit(RailRunContext ctx)
        {
            StairParameters p = ctx.Params;
            if (RailingRailBuilder.HasBalusters(p)) Balusters(ctx);
            else if (p.RailingInfill == RailingInfillType.StepMountedBalusters) StepBalusters(ctx);
            else if (p.RailingInfill == RailingInfillType.FramedMeshPanel || p.RailingInfill == RailingInfillType.GlassPanel) Panels(ctx);
            Kickplate(ctx);
        }

        private static double BalusterWidth(RailRunContext ctx)
        {
            double h, w;
            ProfileDimensionParser.Parse(ctx.BalProf, out h, out w);
            return Math.Max(4.0, Math.Max(h, w));
        }

        private static double TopUnder(RailRunContext ctx, double s)
        {
            double m = RailPath.SlopeAt(ctx.TopLine, s);
            // Yuvarlak kupestede agiz boruya oyulur, kutu/lamada alt yuze dayanir
            return RailPath.ZAt(ctx.TopLine, s) - (RailingHelpers.IsRound(ctx.TopProf) ? 0.0 : ctx.TopRailH / 2.0 * Math.Sqrt(1.0 + m * m));
        }

        private static PlaneSpec Cut(RailRunContext ctx, double s, double z, double slope)
        {
            Vector3 d = ctx.Path.DirAt(s);
            return new PlaneSpec { Origin = ctx.Path.At(s, 0, z), AxisX = new Vector3(d.X, d.Y, slope).Normalized(), AxisY = ctx.Path.OutAt(s) };
        }

        private static void Bar(RailRunContext ctx, double s, double z0, double m0, double z1, double m1)
        {
            if (z1 - z0 < 40.0) return;
            Point3 q = ctx.Path.At(s, 0, 0);
            double h, w;
            ProfileDimensionParser.Parse(ctx.BalProf, out h, out w);
            bool alongY = Math.Abs(ctx.Path.DirAt(s).Y) > (ctx.Standalone ? Math.Abs(ctx.Path.DirAt(s).X) : 0.5), turned = ((int)ctx.Params.RailingBalusterRotation & 1) == 1;
            ctx.Result.Beams.Add(new BeamSpec
            {
                Start = new Point3(q.X, q.Y, z0 - 20.0), End = new Point3(q.X, q.Y, z1 + 20.0),
                Profile = ctx.BalProf, Material = ctx.BalMat, Name = ctx.BalName, PartPrefix = ctx.BalPre, PartStartNumber = ctx.BalNo,
                AssemblyPrefix = ctx.AsmPrefix, AssemblyStartNumber = ctx.AsmStart, Class = ctx.BalCls,
                PlanePosition = BeamPlane.Middle, DepthPosition = BeamDepth.Middle,
                Rotation = (ProfileRotation)(((int)ctx.Params.RailingBalusterRotation + (alongY ? 0 : 1)) % 4),
                CheckDir = ctx.Path.DirAt(s), CheckExtent = turned ? h : w, RotationOffset = RailingHelpers.Skew(ctx.Path.DirAt(s)),
                Role = BeamRole.RailingBaluster, StartFitting = Cut(ctx, s, z0, m0), EndFitting = Cut(ctx, s, z1, m1), AssemblyGroup = ctx.AsmGroup
            });
        }

        /// <summary>Iki dikme arasinda net acikligi verilen degeri asmayan yerler.</summary>
        private static List<double> Spread(RailRunContext ctx, int bay, double w)
        {
            double a = ctx.Posts[bay].S + ctx.PostRun / 2.0, b = ctx.Posts[bay + 1].S - ctx.PostRun / 2.0, gap = Math.Max(20.0, ctx.Params.RailingBalusterMaxGap);
            var v = new List<double>();
            int n = (int)Math.Ceiling((b - a - gap) / (gap + w) - 1e-6);
            if (n < 1) return v;
            double free = (b - a - n * w) / (n + 1);
            for (int k = 0; k < n; k++) v.Add(a + free + w / 2.0 + k * (free + w));
            return v;
        }

        private static void Balusters(RailRunContext ctx)
        {
            var lines = new List<List<SZ>> { RailingRailBuilder.BottomLine(ctx) };
            lines.AddRange(RailingRailBuilder.MidLines(ctx));
            double w = BalusterWidth(ctx);
            for (int i = 0; i < ctx.Posts.Count - 1; i++)
            {
                if (!RailingRailBuilder.BayOpen(ctx, i, lines[0])) continue;
                foreach (double s in Spread(ctx, i, w))
                    for (int k = 0; k < lines.Count; k++)
                    {
                        // Parmaklik kayitlarin arasina oturur; ara kayit varsa her aralik ayri parca
                        double m0 = RailPath.SlopeAt(lines[k], s);
                        double z0 = RailPath.ZAt(lines[k], s) + ctx.MidRailH / 2.0 * Math.Sqrt(1.0 + m0 * m0);
                        double m1, z1;
                        if (k == lines.Count - 1) { m1 = RailPath.SlopeAt(ctx.TopLine, s); z1 = TopUnder(ctx, s); }
                        else { m1 = RailPath.SlopeAt(lines[k + 1], s); z1 = RailPath.ZAt(lines[k + 1], s) - ctx.MidRailH / 2.0 * Math.Sqrt(1.0 + m1 * m1); }
                        Bar(ctx, s, z0, m0, z1, m1);
                    }
            }
        }

        /// <summary>Kollarda her basamaga, sahanlikta doseme ustune dikilen parmakliklar.</summary>
        private static void StepBalusters(RailRunContext ctx)
        {
            StairParameters p = ctx.Params;
            RailPath r = ctx.Path;
            double w = BalusterWidth(ctx);
            bool onEdge = p.StringerType == StringerType.PlateStraight && ctx.Lateral >= p.StairWidth / 2.0;
            int per = Math.Max(1, Math.Min(4, p.RailingBalustersPerStep));
            List<SZ> pitch = r.Line(0, 0);
            var spots = new List<double>();
            foreach (FlightSegment fl in ctx.Plan.Flights)
                for (double s = 0.5; s < r.Length; s += 5.0)
                {
                    // Kolun hat uzerindeki baslangici
                    FlightSegment f; double x;
                    if (!RailingPostPlanner.OnFlight(ctx.Plan, r.At(s, 0, 0), r.DirAt(s), ctx.Lateral, out f, out x) || f != fl) continue;
                    double s0 = s - x;
                    for (int i = 0; i < fl.TreadCount; i++)
                        for (int k = 0; k < per; k++) spots.Add(s0 + (i + (k + 0.5) / per) * fl.Going);
                    break;
                }
            for (int i = 0; i < ctx.Posts.Count - 1; i++)
                if (r.IsGuarded(ctx.Posts[i].S, ctx.Posts[i + 1].S) && (ctx.Standalone || r.SpanAt(0.5 * (ctx.Posts[i].S + ctx.Posts[i + 1].S)).IsLanding))
                    foreach (double s in Spread(ctx, i, w))
                    {
                        RailSpan sp = r.SpanAt(s);
                        if (!ctx.Standalone && !sp.IsLanding) continue;
                        // Ust kolun ilk basamak burnu sahanligin ustune tasar; parmaklik onun onunde kalir
                        spots.Add(sp != r.Spans[r.Spans.Count - 1] && sp.IsLanding ? Math.Min(s, sp.S1 - Math.Max(0.0, p.TreadNosing) - w / 2.0 - 2.0) : s);
                    }

            double min = (ctx.PostRun + w) / 2.0 + 5.0;
            foreach (double s0 in spots)
            {
                double s = s0;
                foreach (PostPlacement pp in ctx.Posts)
                {
                    if (Math.Abs(pp.S - s) >= min) continue;
                    // Dikmeye denk gelen parmaklik yana kayar; o yanda baska basamak varsa obur yana, orada da varsa konmaz
                    double near = pp.S + (s >= pp.S ? min : -min), far = pp.S + (s >= pp.S ? -min : min);
                    s = onEdge || SameFloor(ctx, pitch, s0, near, w) ? near : (SameFloor(ctx, pitch, s0, far, w) ? far : double.NaN);
                    break;
                }
                if (double.IsNaN(s)) continue;
                double m0 = 0, z0;
                if (onEdge) { m0 = RailPath.SlopeAt(pitch, s); z0 = RailPath.ZAt(pitch, s) + RailingHelpers.PlateLift(p, m0); }
                else
                {
                    string c;
                    z0 = RailingMountBuilder.SurfaceZ(ctx, new PostPlacement { S = s, P = r.At(s, 0, RailPath.ZAt(pitch, s)), Run = r.DirAt(s) }, out c);
                    if (ctx.Standalone) m0 = RailPath.SlopeAt(pitch, s);
                }
                Bar(ctx, s, z0, m0, TopUnder(ctx, s), RailPath.SlopeAt(ctx.TopLine, s));
            }
        }

        private static bool SameFloor(RailRunContext ctx, List<SZ> pitch, double from, double to, double w)
        {
            if (ctx.Standalone) return true;
            RailPath r = ctx.Path;
            double[] z = new double[3];
            double[] at = { from, to - w / 2.0 - 2.0, to + w / 2.0 + 2.0 };
            string c;
            for (int i = 0; i < 3; i++) z[i] = RailingMountBuilder.SurfaceZ(ctx, new PostPlacement { S = at[i], P = r.At(at[i], 0, RailPath.ZAt(pitch, at[i])), Run = r.DirAt(at[i]) }, out c);
            return Math.Abs(z[0] - z[1]) < 1.0 && Math.Abs(z[0] - z[2]) < 1.0;
        }

        private static void Panels(RailRunContext ctx)
        {
            StairParameters p = ctx.Params;
            bool glass = p.RailingInfill == RailingInfillType.GlassPanel;
            double gap = Math.Max(glass ? 10.0 : 8.0, p.RailingPanelGap);
            double thk = p.RailingPanelThickness > 0.5 ? p.RailingPanelThickness : (glass ? 12.0 : 3.0);
            string mat = string.IsNullOrEmpty(p.RailingPanelMaterial) ? (glass ? "GLASS" : ctx.MidMat) : p.RailingPanelMaterial;
            string cls = string.IsNullOrEmpty(p.RailingPanelClass) ? "12" : p.RailingPanelClass;
            string frame = string.IsNullOrEmpty(p.RailingPanelFrameProfile) ? "P25*25*2" : p.RailingPanelFrameProfile;
            double fh, fw;
            ProfileDimensionParser.Parse(frame, out fh, out fw);
            bool rail = RailingRailBuilder.HasBottomRail(p);
            double lf = rail ? RailingRailBuilder.BottomAxis(ctx, false) + ctx.MidRailH / 2.0 + gap : Math.Max(80.0 + ctx.Floor, RailingRailBuilder.Clear(ctx, false) + gap);
            double ll = rail ? RailingRailBuilder.BottomAxis(ctx, true) + ctx.MidRailH / 2.0 + gap : Math.Max(80.0 + ctx.Floor, RailingRailBuilder.Clear(ctx, true) + gap);
            List<SZ> bot = ctx.Path.Line(lf, ll);
            double slope = ctx.Plan.RiserInfo.RiserHeight / Math.Max(1.0, ctx.Plan.RiserInfo.ActualGoing);
            double under = ctx.TopRailH / 2.0 * Math.Sqrt(1.0 + slope * slope) + gap;

            for (int i = 0; i < ctx.Posts.Count - 1; i++)
            {
                double sa = ctx.Posts[i].S, sb = ctx.Posts[i + 1].S;
                if (ctx.Path.HasCornerBetween(sa, sb) || !RailingRailBuilder.BayOpen(ctx, i, bot) || RailPath.HasJump(ctx.TopLine, sa, sb)) continue;
                double a = sa + ctx.PostRun / 2.0 + gap, b = sb - ctx.PostRun / 2.0 - gap;
                if (b - a < 60.0) continue;

                if (glass)
                {
                    ctx.Result.Plates.Add(Sheet(ctx, bot, a, b, 0, under, 0, thk, mat, "CAM_PANEL", "CM", cls));
                    foreach (int e in new[] { 0, 1 })
                    {
                        double s = e == 0 ? a : b, from = e == 0 ? sa + ctx.PostRun / 2.0 : sb - ctx.PostRun / 2.0, to = e == 0 ? a + 30.0 : b - 30.0;
                        double zl = RailPath.ZAt(bot, s) + 110.0, zh = RailPath.ZAt(ctx.TopLine, s) - under - 110.0;
                        foreach (double z in new[] { zl, zh })
                            foreach (int f in new[] { -1, 1 })
                                ctx.Result.Plates.Add(RailingHelpers.Plate(ctx, ctx.Path.At((from + to) / 2.0, f * (thk / 2.0 + 4.0), z), ctx.Path.DirAt(s), Math.Abs(to - from) / 2.0, Up, 22.5, 8.0,
                                    ctx.TopMat, "CAM_KLIPS", "CK", 1, "3", null));
                    }
                    continue;
                }

                // Kaset: cevre cercevesi + icine oturan sac + dikmeye dort kulak
                double hw = fw / 2.0, k = Math.Sqrt(1.0 + slope * slope);
                var part = new RailingRailBuilder.RailPart { Prof = frame, Mat = ctx.MidMat, Cls = ctx.MidCls, Name = "KASET_CERC", Pre = "KC", Side = fw };
                List<SZ> lo = Shift(bot, fh / 2.0 * k), hi = Shift(ctx.TopLine, -under - fh / 2.0 * k);
                RailingRailBuilder.Between(ctx, lo, a + fw, b - fw, 0, part, BeamRole.RailingPanelFrame);
                RailingRailBuilder.Between(ctx, hi, a + fw, b - fw, 0, part, BeamRole.RailingPanelFrame);
                foreach (double s in new[] { a + hw, b - hw })
                {
                    double z0 = RailPath.ZAt(bot, s), z1 = RailPath.ZAt(ctx.TopLine, s) - under;
                    Point3 q = ctx.Path.At(s, 0, 0);
                    ctx.Result.Beams.Add(new BeamSpec
                    {
                        Start = new Point3(q.X, q.Y, z0 - 20.0), End = new Point3(q.X, q.Y, z1 + 20.0), Profile = frame, Material = part.Mat, Name = part.Name, PartPrefix = part.Pre,
                        AssemblyPrefix = ctx.AsmPrefix, AssemblyStartNumber = ctx.AsmStart, Class = part.Cls, PlanePosition = BeamPlane.Middle, DepthPosition = BeamDepth.Middle,
                        Role = BeamRole.RailingPanelFrame, StartFitting = Cut(ctx, s, z0, RailPath.SlopeAt(bot, s)), EndFitting = Cut(ctx, s, z1, RailPath.SlopeAt(ctx.TopLine, s)), AssemblyGroup = ctx.AsmGroup
                    });
                }
                ctx.Result.Plates.Add(Sheet(ctx, bot, a + fw, b - fw, fh * k, under + fh * k, 0, thk, mat, "KASET_PANEL", "PN", cls));
                foreach (int e in new[] { 0, 1 })
                {
                    double s = e == 0 ? a : b, from = e == 0 ? sa + ctx.PostRun / 2.0 : sb - ctx.PostRun / 2.0;
                    foreach (double z in new[] { RailPath.ZAt(bot, s) + 80.0, RailPath.ZAt(ctx.TopLine, s) - under - 80.0 })
                        ctx.Result.Plates.Add(RailingHelpers.Plate(ctx, ctx.Path.At((from + s) / 2.0, 0, z), ctx.Path.DirAt(s), Math.Abs(s - from) / 2.0, Up, 20.0, 8.0, ctx.MidMat, "PANEL_KULAK", "PK", 1, ctx.MidCls, null));
                }
            }
        }

        private static List<SZ> Shift(List<SZ> l, double dz)
        {
            var r = new List<SZ>();
            foreach (SZ q in l) r.Add(new SZ(q.S, q.Z + dz));
            return r;
        }

        /// <summary>Alt cizgi ile kupeste arasinda, kirilmalari izleyen dusey sac.</summary>
        private static ContourPlateSpec Sheet(RailRunContext ctx, List<SZ> bot, double a, double b, double upBot, double downTop, double lateral, double thk, string mat, string name, string pre, string cls)
        {
            ContourPlateSpec pl = RailingHelpers.Plate(ctx, new Point3(0, 0, 0), Up, 1, Up, 1, thk, mat, name, pre, 1, cls, null);
            pl.Points = ctx.Path.Polyline(bot, a, b, lateral, upBot);
            List<Point3> top = ctx.Path.Polyline(ctx.TopLine, a, b, lateral, -downTop);
            top.Reverse();
            pl.Points.AddRange(top);
            return pl;
        }

        /// <summary>Tekmelik dikmelerin ic yuzunde kesintisiz gider.</summary>
        private static void Kickplate(RailRunContext ctx)
        {
            StairParameters p = ctx.Params;
            if (p.RailingKickplateMode == RailingKickplateMode.None || p.RailingKickplateHeight <= 1.0 || p.RailingKickplateThickness <= 0.5) return;
            RailPath r = ctx.Path;
            bool all = p.RailingKickplateMode == RailingKickplateMode.AllFlightsAndLandings;
            double g = Math.Max(0.0, p.RailingKickplateGap), h = p.RailingKickplateHeight, thk = p.RailingKickplateThickness;
            double lat = -(ctx.PostLat + thk) / 2.0;
            double slope = ctx.Plan.RiserInfo.RiserHeight / Math.Max(1.0, ctx.Plan.RiserInfo.ActualGoing);
            List<SZ> line = r.Line(RailingHelpers.PlateLift(p, slope) + g + ctx.Floor, RailingHelpers.PlateLift(p, 0) + g + ctx.Floor);

            var cuts = new List<double> { r.A - ctx.EndOver, r.B + ctx.EndOver };
            foreach (SZ q in line) cuts.Add(q.S);
            for (int i = 1; i < r.VS.Count - 1; i++) cuts.Add(r.VS[i]);
            foreach (RailSpan sp in r.Spans) { cuts.Add(sp.S0); cuts.Add(sp.S1); }
            cuts.Sort();
            for (int i = 0; i < cuts.Count - 1; i++)
            {
                double a = cuts[i], b = cuts[i + 1], mid = (a + b) / 2.0;
                if (b - a < 20.0 || mid < cutsMin(r, ctx) || mid > cutsMax(r, ctx) || !r.IsGuarded(a, b)) continue;
                double m = RailPath.SlopeAt(line, mid);
                if (!all && (!r.SpanAt(mid).IsLanding || Math.Abs(m) > 0.01)) continue;
                double za = RailPath.ZAt(line, mid) + m * (a - mid), zb = RailPath.ZAt(line, mid) + m * (b - mid);
                // Koseye 21 mm'den yakin ofsetli noktalar gonye noktasina tasinir
                Point3 pa = r.At(a, lat, za), pb = r.At(b, lat, zb);
                if (MountHosts.Dot(pb - pa, r.DirAt(mid)) < 20.0) continue;
                ContourPlateSpec pl = RailingHelpers.Plate(ctx, pa, Up, 1, Up, 1, thk, ctx.TopMat, string.IsNullOrEmpty(p.RailingKickplateName) ? "TEKMELIK" : p.RailingKickplateName,
                    string.IsNullOrEmpty(p.RailingKickplatePartPrefix) ? "KT" : p.RailingKickplatePartPrefix, 1, string.IsNullOrEmpty(p.RailingKickplateClass) ? ctx.TopCls : p.RailingKickplateClass, null);
                pl.Points = new List<Point3> { pa, pb, new Point3(pb.X, pb.Y, zb + h), new Point3(pa.X, pa.Y, za + h) };
                ctx.Result.Plates.Add(pl);
            }
        }

        private static double cutsMin(RailPath r, RailRunContext ctx) { return r.A - ctx.EndOver; }
        private static double cutsMax(RailPath r, RailRunContext ctx) { return r.B + ctx.EndOver; }
    }
}
