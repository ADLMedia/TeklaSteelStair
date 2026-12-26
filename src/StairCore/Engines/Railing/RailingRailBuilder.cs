using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines.Railing
{
    /// <summary>Kupeste, alt/ara kayitlar, tutunma ve duvar kupestesi, uc donusleri.</summary>
    internal static class RailingRailBuilder
    {
        private static readonly Vector3 Up = new Vector3(0, 0, 1);

        // ---- Ortak yukseklikler ----

        public static bool HasBalusters(StairParameters p)
        {
            return p.RailingInfill == RailingInfillType.VerticalBalusters || p.RailingInfill == RailingInfillType.RailsAndBalusters;
        }

        public static bool HasBottomRail(StairParameters p) { return p.RailingBottomRailEnabled || HasBalusters(p); }

        private static double KickTop(StairParameters p) { return Math.Max(0.0, p.RailingKickplateGap) + Math.Max(1.0, p.RailingKickplateHeight); }

        /// <summary>Burun cizgisinin/dosemenin ustunde tekmelik ve yan sacin biten kotu.</summary>
        public static double Clear(RailRunContext ctx, bool landing)
        {
            StairParameters p = ctx.Params;
            double z = RailingHelpers.PlateLift(p, landing ? 0.0 : ctx.Plan.RiserInfo.RiserHeight / Math.Max(1.0, ctx.Plan.RiserInfo.ActualGoing));
            bool kick = p.RailingKickplateMode == RailingKickplateMode.AllFlightsAndLandings || (landing && p.RailingKickplateMode == RailingKickplateMode.LandingsOnly);
            return z + ctx.Floor + (kick ? KickTop(p) : 0.0);
        }

        /// <summary>
        /// Kirilma dikmenin hemen yanindaysa dikmeye alinir: iki yandaki kayit duz gelir, arada kisa parca kalmaz.
        /// Dikmeden kesintisiz gecen kayitta (yuze kaynakli, ince cubuk) uygulanmaz.
        /// </summary>
        private static List<SZ> Ease(RailRunContext ctx, List<SZ> line)
        {
            if (ctx.Posts == null || Through(ctx)) return line;
            var o = new List<SZ>(line);
            for (int i = 1; i < o.Count - 1; i++)
            {
                SZ a = o[i - 1], k = o[i], b = o[i + 1];
                if (k.S - a.S < 0.5 || b.S - k.S < 0.5) continue;
                foreach (PostPlacement pp in ctx.Posts)
                {
                    double d = Math.Abs(pp.S - k.S);
                    if (d < 0.5 || d > 150.0 || pp.S <= a.S + 1.0 || pp.S >= b.S - 1.0) continue;
                    if (ctx.Path.HasCornerBetween(Math.Min(pp.S, k.S) - 1.0, Math.Max(pp.S, k.S) + 1.0)) continue;
                    o[i] = new SZ(pp.S, k.Z + (k.Z - a.Z) / (k.S - a.S) * (pp.S - k.S));
                    o.Insert(i + 1, new SZ(pp.S, k.Z + (b.Z - k.Z) / (b.S - k.S) * (pp.S - k.S)));
                    i++;
                    break;
                }
            }
            return o;
        }

        private static bool Through(RailRunContext ctx)
        {
            return Math.Abs(HasBalusters(ctx.Params) ? 0.0 : RailingHelpers.FaceShift(ctx, ctx.MidRailW)) > 1.0
                || (ctx.Params.RailingRailMountStyle == RailingRailMountStyle.TopOverPost && ctx.MidRailW <= 16.0 && ctx.MidRailH <= 16.0);
        }

        /// <summary>Alt kayit ekseni.</summary>
        public static double BottomAxis(RailRunContext ctx, bool landing)
        {
            StairParameters p = ctx.Params;
            double c = Math.Max(20.0, p.RailingBottomRailEnabled ? p.RailingBottomRailClearance : 80.0);
            return Math.Max(c + ctx.Floor, Clear(ctx, landing) + 10.0) + ctx.MidRailH / 2.0;
        }

        public static List<SZ> BottomLine(RailRunContext ctx) { return Ease(ctx, ctx.Path.Line(BottomAxis(ctx, false), BottomAxis(ctx, true))); }

        /// <summary>Ara kayit eksenleri: elle verilen kotlar ya da alt sinir ile kupeste arasinda esit.</summary>
        public static List<List<SZ>> MidLines(RailRunContext ctx)
        {
            StairParameters p = ctx.Params;
            var lines = new List<List<SZ>>();
            if (p.RailingInfill != RailingInfillType.HorizontalRails && p.RailingInfill != RailingInfillType.RailsAndBalusters) return lines;
            List<double> manual = RailingHelpers.ParseTeklaNumberList(p.RailingMidHeightsList);
            if (manual.Count > 0)
            {
                manual.Sort();
                foreach (double h in manual) if (h >= 10.0) lines.Add(Ease(ctx, ctx.Path.Line(h + ctx.Floor, h + ctx.Floor)));
                return lines;
            }
            int n = Math.Max(0, Math.Min(8, p.RailingMidRailCount));
            bool bot = HasBottomRail(p);
            double lf = bot ? BottomAxis(ctx, false) : Clear(ctx, false), ll = bot ? BottomAxis(ctx, true) : Clear(ctx, true);
            double tf = ctx.FlightHeight - ctx.TopRailH / 2.0, tl = ctx.LandingHeight - ctx.TopRailH / 2.0;
            bool sameUsed = false;
            for (int k = 1; k <= n; k++)
            {
                double f = (double)k / (n + 1);
                double hf = lf + f * (tf - lf), hl = ll + f * (tl - ll);
                // Kupesteyle ayni aralikta giderse butun kayitlar ayni dikmede kirilir; sahanlikta en alttaki bosluk 500 mm'yi gecmez
                double same = tl - (tf - hf);
                if (same - (k == 1 ? ll : 0.0) <= 500.0 || k > 1 && lines.Count > 0 && sameUsed) { hl = same; sameUsed = true; }
                lines.Add(Ease(ctx, ctx.Path.Line(hf, hl)));
            }
            return lines;
        }

        /// <summary>Iki dikme arasi dolgu/ara kayit alabilir mi? Dusey sicrama ve dar kova donusu bos gecilir.</summary>
        public static bool BayOpen(RailRunContext ctx, int i, List<SZ> line)
        {
            double a = ctx.Posts[i].S, b = ctx.Posts[i + 1].S;
            return ctx.Path.IsGuarded(a, b) && !RailPath.HasJump(line, a, b);
        }

        // ---- Kupeste ----

        public static void EmitTopHandrail(RailRunContext ctx)
        {
            StairParameters p = ctx.Params;
            RailPath r = ctx.Path;
            double half = ctx.PostRun / 2.0;
            bool sCut = p.RailingStartEndStyle == RailingEndStyle.StraightCut, eCut = p.RailingTopEndStyle == RailingEndStyle.StraightCut;
            bool butt = p.RailingRailMountStyle == RailingRailMountStyle.ButtBetweenPosts && ctx.Posts.Count > 1;

            List<Point3> pts = r.Polyline(ctx.TopLine, sCut && !butt ? r.A - ctx.EndOver : r.A, eCut && !butt ? r.B + ctx.EndOver : r.B, 0, 0);
            var first = new List<Point3>(); var last = new List<Point3>();
            double foot = ctx.FlightMount == RailingMountType.TopWelded || ctx.FlightMount == RailingMountType.TopBasePlate ? 100.0 : 60.0;
            Ends(p, pts, half, r.OutAt(r.A), r.OutAt(r.B), ZFloor(ctx, r.A) + foot, ZFloor(ctx, r.B) + foot, 100.0, first, last);

            if (!butt)
            {
                first.AddRange(pts); first.AddRange(last);
                Chain(ctx, first, Top(ctx), BeamRole.RailingHandrail, null, null);
                pts = first;
            }
            else
            {
                for (int i = 0; i < ctx.Posts.Count - 1; i++)
                    Between(ctx, ctx.TopLine, ctx.Posts[i].S + half, ctx.Posts[i + 1].S - half, 0, Top(ctx), BeamRole.RailingHandrail);
                if (first.Count > 0) { first.Add(pts[0]); Chain(ctx, first, Top(ctx), BeamRole.RailingHandrail, null, VerticalCut(pts[0] + r.DirAt(r.A) * -half, r.DirAt(r.A))); }
                if (last.Count > 0) { last.Insert(0, pts[pts.Count - 1]); Chain(ctx, last, Top(ctx), BeamRole.RailingHandrail, VerticalCut(pts[pts.Count - 1] + r.DirAt(r.B) * half, r.DirAt(r.B)), null); }
            }

            if (p.RailingStartEndStyle == RailingEndStyle.WallReturn && first.Count > 0) WallFlange(ctx, first[0], r.OutAt(r.A), "START");
            if (p.RailingTopEndStyle == RailingEndStyle.WallReturn && last.Count > 0) WallFlange(ctx, last[last.Count - 1], r.OutAt(r.B), "END");
            if (p.RailingEndCapsEnabled && !butt && pts.Count > 1)
            {
                int n = pts.Count;
                if (sCut || p.RailingStartEndStyle == RailingEndStyle.HorizontalExtension) EndCap(ctx, pts[0], (pts[0] - pts[1]).Normalized(), "S");
                if (eCut || p.RailingTopEndStyle == RailingEndStyle.HorizontalExtension) EndCap(ctx, pts[n - 1], (pts[n - 1] - pts[n - 2]).Normalized(), "E");
            }
        }

        private static double ZFloor(RailRunContext ctx, double s) { return RailPath.ZAt(ctx.Path.Line(0, 0), s); }

        /// <summary>Uc donusleri. first: hattan once gelen noktalar (disdan ice), last: sonrakiler.</summary>
        private static void Ends(StairParameters p, List<Point3> pts, double half, Vector3 outA, Vector3 outB, double zLowA, double zLowB, double wall, List<Point3> first, List<Point3> last)
        {
            Vector3 dA = Flat(pts[0] - pts[1]), dB = Flat(pts[pts.Count - 1] - pts[pts.Count - 2]);
            first.AddRange(EndPoints(p, p.RailingStartEndStyle, pts[0], dA, outA, half, zLowA, wall));
            first.Reverse();
            last.AddRange(EndPoints(p, p.RailingTopEndStyle, pts[pts.Count - 1], dB, outB, half, zLowB, wall));
        }

        private static Vector3 Flat(Vector3 v)
        {
            var f = new Vector3(v.X, v.Y, 0);
            return f.Length > 1e-6 ? f.Normalized() : new Vector3(1, 0, 0);
        }

        private static List<Point3> EndPoints(StairParameters p, RailingEndStyle style, Point3 e, Vector3 d, Vector3 outN, double half, double zLow, double wall)
        {
            var v = new List<Point3>();
            double ext = Math.Max(0.0, p.RailingEndExtension);
            if (style == RailingEndStyle.HorizontalExtension) { if (ext >= half + 1.0) v.Add(e + d * ext); }
            else if (style == RailingEndStyle.WallReturn) v.Add(e + outN * wall);
            else if (style == RailingEndStyle.ReturnToPost || style == RailingEndStyle.ClosedLoopReturn)
            {
                // Ileri, asagi, dikmeye geri: ucta takilacak acik boru kalmaz. Kapali donus alt kayda kadar iner
                double x = Math.Max(half + 60.0, Math.Min(ext, 220.0));
                double z = style == RailingEndStyle.ClosedLoopReturn ? zLow : e.Z - Math.Min(300.0, (e.Z - zLow) * 0.5);
                Point3 o = e + d * x, i = e + d * half;
                v.Add(o);
                v.Add(new Point3(o.X, o.Y, z));
                v.Add(new Point3(i.X, i.Y, z));
            }
            return v;
        }

        // ---- Alt ve ara kayitlar ----

        public static void EmitBottomAndMidRails(RailRunContext ctx)
        {
            StairParameters p = ctx.Params;
            if (HasBottomRail(p)) Lower(ctx, BottomLine(ctx), BeamRole.RailingBottomRail);
            foreach (List<SZ> l in MidLines(ctx)) Lower(ctx, l, BeamRole.RailingMidRail);
        }

        private static void Lower(RailRunContext ctx, List<SZ> line, BeamRole role)
        {
            double shift = HasBalusters(ctx.Params) ? 0.0 : RailingHelpers.FaceShift(ctx, ctx.MidRailW); // parmaklikli korkulukta kayitlar dikme ekseninde
            bool through = Through(ctx); // ince cubuk/halat dikmeden gecer, boru dikmeler arasinda kesilir
            double half = ctx.PostRun / 2.0;
            int n = ctx.Posts.Count;
            for (int i = 0; i < n - 1; i++)
            {
                if (!BayOpen(ctx, i, line)) continue;
                if (!through) { Between(ctx, line, ctx.Posts[i].S + half, ctx.Posts[i + 1].S - half, 0, Mid(ctx), role); continue; }
                int j = i;
                while (j + 1 < n - 1 && BayOpen(ctx, j + 1, line)) j++;
                Chain(ctx, ctx.Path.Polyline(line, i == 0 ? ctx.Posts[i].S - ctx.EndOver : ctx.Posts[i].S - half, j + 1 == n - 1 ? ctx.Posts[j + 1].S + ctx.EndOver : ctx.Posts[j + 1].S + half, shift, 0), Mid(ctx), role, null, null);
                i = j;
            }
        }

        private static PlaneSpec VerticalCut(Point3 at, Vector3 run)
        {
            return new PlaneSpec { Origin = at, AxisX = new Vector3(-run.Y, run.X, 0), AxisY = Up };
        }

        public static void Between(RailRunContext ctx, List<SZ> line, double a, double b, double shift, RailPart part, BeamRole role)
        {
            if (b - a < 15.0) return;
            List<Point3> pts = ctx.Path.Polyline(line, a, b, shift, 0);
            Chain(ctx, pts, part, role, VerticalCut(pts[0], ctx.Path.DirAt(a)), VerticalCut(pts[pts.Count - 1], ctx.Path.DirAt(b)));
        }

        // ---- Tutunma ve duvar kupestesi ----

        public static void EmitOffsetGrabRail(RailRunContext ctx)
        {
            StairParameters p = ctx.Params;
            if (!p.RailingGrabRailEnabled) return;
            RailPart g = Top(ctx);
            g.Prof = string.IsNullOrEmpty(p.RailingGrabRailProfile) ? "D33.7*2.6" : p.RailingGrabRailProfile;
            g.Name = "TUTUNMA_KP"; g.Rot = ProfileRotation.Top;
            double h, w;
            RailingHelpers.VerticalAndSide(g.Prof, g.Rot, out h, out w);
            g.Side = w;
            double off = Math.Max(ctx.PostLat / 2.0 + w / 2.0 + 15.0, p.RailingGrabRailOffset);
            double dz = p.RailingGrabRailZOffset - h / 2.0;
            List<SZ> line = ctx.Path.Line(ctx.FlightHeight + dz, ctx.LandingHeight + dz);
            Chain(ctx, ctx.Path.Polyline(line, ctx.Path.A - ctx.EndOver, ctx.Path.B + ctx.EndOver, -off, 0), g, BeamRole.RailingGrabRail, null, null);
            for (int i = 0; i < ctx.Posts.Count - (ctx.Closed ? 1 : 0); i++)
            {
                PostPlacement pp = ctx.Posts[i];
                double z = RailPath.ZAt(line, pp.S);
                if (z > pp.RailZ) continue;
                Rod(ctx, new Point3(pp.P.X, pp.P.Y, z) + pp.Out * (-ctx.PostLat / 2.0), new Point3(pp.P.X, pp.P.Y, z) + pp.Out * (-(off - w / 2.0)), "KP_DIRSEK");
            }
        }

        /// <summary>Duvara baglanan kupeste: hat duvar yuzundedir (kol genisligi), boru iceride.</summary>
        public static void EmitWallHandrailOnly(RailRunContext ctx)
        {
            StairParameters p = ctx.Params;
            double off = Math.Max(ctx.TopRailW / 2.0 + 25.0, p.RailingGrabRailOffset > 0 ? p.RailingGrabRailOffset : 65.0);
            List<Point3> pts = ctx.Path.Polyline(ctx.TopLine, ctx.Path.A, ctx.Path.B, -off, 0);
            var first = new List<Point3>(); var last = new List<Point3>();
            Ends(p, pts, 0, ctx.Path.OutAt(ctx.Path.A), ctx.Path.OutAt(ctx.Path.B), ZFloor(ctx, ctx.Path.A) + 100.0, ZFloor(ctx, ctx.Path.B) + 100.0, off, first, last);
            first.AddRange(pts); first.AddRange(last);
            Chain(ctx, first, Top(ctx), BeamRole.RailingHandrail, null, null);
            if (p.RailingStartEndStyle == RailingEndStyle.WallReturn) WallFlange(ctx, first[0], ctx.Path.OutAt(ctx.Path.A), "START");
            if (p.RailingTopEndStyle == RailingEndStyle.WallReturn) WallFlange(ctx, first[first.Count - 1], ctx.Path.OutAt(ctx.Path.B), "END");
            for (int i = 0; i < ctx.Posts.Count - (ctx.Closed ? 1 : 0); i++)
            {
                PostPlacement s = ctx.Posts[i];
                var wall = new Point3(s.P.X, s.P.Y, s.RailZ);
                Rod(ctx, wall, wall + s.Out * (-(off - ctx.TopRailW / 2.0)), "DUVAR_DIRSEK");
                WallFlange(ctx, wall, s.Out, "WB_" + i);
            }
        }

        private static void Rod(RailRunContext ctx, Point3 a, Point3 b, string name)
        {
            if (a.DistanceTo(b) < 8.0) return;
            RailPart t = Top(ctx);
            ctx.Result.Beams.Add(new BeamSpec
            {
                Start = a, End = b, Profile = "D14", Material = t.Mat, Name = name, PartPrefix = t.Pre, PartStartNumber = t.No,
                AssemblyPrefix = ctx.AsmPrefix, AssemblyStartNumber = ctx.AsmStart, Class = t.Cls,
                PlanePosition = BeamPlane.Middle, DepthPosition = BeamDepth.Middle, Role = BeamRole.RailingBracket, AssemblyGroup = ctx.AsmGroup
            });
        }

        // ---- Parca uretimi ----

        public class RailPart
        {
            public string Prof, Mat, Cls, Name, Pre;
            public int No = 1;
            public ProfileRotation Rot;
            public double Side; // enine olcu
        }

        public static RailPart Top(RailRunContext c)
        {
            return new RailPart { Prof = c.TopProf, Mat = c.TopMat, Cls = c.TopCls, Name = c.TopName, Pre = c.TopPre, No = c.TopNo, Rot = c.Params.RailingTopRotation, Side = c.TopRailW };
        }

        public static RailPart Mid(RailRunContext c)
        {
            return new RailPart { Prof = c.MidProf, Mat = c.MidMat, Cls = c.MidCls, Name = c.MidName, Pre = c.MidPre, No = c.MidNo, Rot = c.Params.RailingMidRotation, Side = c.MidRailW };
        }

        /// <summary>Noktalardan gecen parcalar: gonyeli kirisler ya da tek parca bukulmus boru.</summary>
        public static void Chain(RailRunContext ctx, List<Point3> pts, RailPart t, BeamRole role, PlaneSpec startCut, PlaneSpec endCut)
        {
            int n = pts.Count;
            if (n < 2) return;
            bool isMain = !ctx.IsMainPlaced;
            if (ctx.Params.RailingCornerType == RailingCornerType.BentPolyBeam && n > 2)
            {
                var pb = new PolyBeamSpec
                {
                    Profile = t.Prof, Material = t.Mat, Name = t.Name, PartPrefix = t.Pre, PartStartNumber = t.No,
                    AssemblyPrefix = ctx.AsmPrefix, AssemblyStartNumber = ctx.AsmStart, Class = t.Cls, Rotation = t.Rot,
                    AssemblyGroup = ctx.AsmGroup, IsGroupMainPart = isMain,
                    ParentAssemblyGroup = isMain ? ctx.ParentGroup : null, ConnectAsSubAssembly = isMain && ctx.AsSubAsm
                };
                for (int i = 0; i < n; i++)
                {
                    double rad = 0;
                    if (i > 0 && i < n - 1)
                    {
                        Vector3 u = pts[i] - pts[i - 1], v = pts[i + 1] - pts[i];
                        double cos = Math.Max(-0.999, Math.Min(1.0, MountHosts.Dot(u.Normalized(), v.Normalized())));
                        double tan = Math.Tan(Math.Acos(cos) / 2.0);
                        rad = Math.Max(0.0, ctx.Params.RailingBendRadius);
                        // Kavis komsu parcalarin yarisindan uzun olamaz
                        if (tan > 1e-4) rad = Math.Min(rad, 0.45 * Math.Min(u.Length, v.Length) / tan);
                    }
                    pb.Points.Add(new PolyBeamPointSpec(pts[i], rad));
                }
                ctx.Result.PolyBeams.Add(pb);
                ctx.IsMainPlaced = true;
                return;
            }

            var joint = new PlaneSpec[n];
            joint[0] = startCut; joint[n - 1] = endCut;
            for (int k = 1; k < n - 1; k++)
            {
                Vector3 u1 = (pts[k - 1] - pts[k]).Normalized(), u2 = (pts[k + 1] - pts[k]).Normalized();
                Vector3 bis = u1 + u2, perp = Vector3.Cross(u1, u2);
                if (perp.Length > 1e-5 && bis.Length > 1e-5) joint[k] = new PlaneSpec { Origin = pts[k], AxisX = bis.Normalized(), AxisY = perp.Normalized() };
            }
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 dir = (pts[i + 1] - pts[i]).Normalized();
                if (dir.Length < 1e-6) continue;
                isMain = !ctx.IsMainPlaced;
                var flat = new Vector3(-dir.Y, dir.X, 0);
                ctx.Result.Beams.Add(new BeamSpec
                {
                    Start = joint[i] != null ? pts[i] + dir * -60.0 : pts[i],
                    End = joint[i + 1] != null ? pts[i + 1] + dir * 60.0 : pts[i + 1],
                    Profile = t.Prof, Material = t.Mat, Name = t.Name, PartPrefix = t.Pre, PartStartNumber = t.No,
                    AssemblyPrefix = ctx.AsmPrefix, AssemblyStartNumber = ctx.AsmStart, Class = t.Cls,
                    PlanePosition = BeamPlane.Middle, DepthPosition = BeamDepth.Middle, Rotation = t.Rot, Role = role,
                    CheckDir = flat, CheckExtent = flat.Length > 0.1 ? t.Side : 0.0,
                    StartFitting = joint[i], EndFitting = joint[i + 1],
                    AssemblyGroup = ctx.AsmGroup, IsGroupMainPart = isMain,
                    ParentAssemblyGroup = isMain ? ctx.ParentGroup : null, ConnectAsSubAssembly = isMain && ctx.AsSubAsm
                });
                ctx.IsMainPlaced = true;
            }
        }

        private static void WallFlange(RailRunContext ctx, Point3 wallPt, Vector3 outN, string suffix)
        {
            StairParameters p = ctx.Params;
            double thk = RailingMountBuilder.PlateThk(p);
            ctx.Result.Plates.Add(RailingHelpers.Plate(ctx, wallPt + outN * (-thk / 2.0), new Vector3(-outN.Y, outN.X, 0), 45.0, Up, 45.0, thk,
                string.IsNullOrEmpty(p.RailingMountPlateMaterial) ? "S235JR" : p.RailingMountPlateMaterial, "DUVAR_FLANS", "DF", 1,
                string.IsNullOrEmpty(p.RailingMountPlateClass) ? "3" : p.RailingMountPlateClass, "RL_WALL_" + ctx.SideKey + "_" + suffix));
        }

        /// <summary>Kupeste ucuna 4 mm kapak; yuvarlak boruda daire.</summary>
        private static void EndCap(RailRunContext ctx, Point3 end, Vector3 axis, string suffix)
        {
            const double thk = 4.0;
            Vector3 u = Vector3.Cross(axis, Up).Normalized(), v = Vector3.Cross(u, axis).Normalized();
            Point3 c = end + axis * (thk / 2.0);
            ContourPlateSpec pl = RailingHelpers.Plate(ctx, c, u, ctx.TopRailW / 2.0, v, ctx.TopRailH / 2.0, thk, ctx.TopMat, "UC_TAPA", "TP", 1, ctx.TopCls, "RL_CAP_" + ctx.SideKey + "_" + suffix);
            if (RailingHelpers.IsRound(ctx.TopProf))
            {
                pl.Points.Clear();
                for (int i = 0; i < 12; i++)
                    pl.Points.Add(c + u * (Math.Cos(i * Math.PI / 6.0) * ctx.TopRailW / 2.0) + v * (Math.Sin(i * Math.PI / 6.0) * ctx.TopRailW / 2.0));
            }
            ctx.Result.Plates.Add(pl);
        }
    }
}
