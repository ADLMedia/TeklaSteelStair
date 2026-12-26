using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines.Railing
{
    /// <summary>
    /// Dikmeler ve ayaklari. Her dikme icin arkasindaki gercek yuz (limon, basamak veya sahanlik kenari) bulunur;
    /// plaka o yuze yaslanir, dikme plakaya deger, delikler ikisinin de icinde kalir.
    /// </summary>
    internal static class RailingMountBuilder
    {
        public static void Emit(RailRunContext ctx)
        {
            StairParameters p = ctx.Params;
            int loose = 0;
            for (int i = 0; i < ctx.Posts.Count - (ctx.Closed ? 1 : 0); i++)
            {
                PostPlacement pp = ctx.Posts[i];
                RailingMountType mount = pp.IsLanding ? ctx.LandingMount : ctx.FlightMount;
                string tag = "RL_MNT_" + ctx.SideKey + "_" + i;
                double zBot; Vector3 cutDir = pp.Run;
                if (RailingHelpers.IsSideMount(mount))
                {
                    if (!Side(ctx, pp, mount, tag, out zBot)) loose++;
                }
                else Top(ctx, pp, mount, tag, out zBot, out cutDir);
                Post(ctx, pp, zBot, cutDir, i);
            }
            if (loose > 0)
                ctx.Result.Warnings.Add(loose + " korkuluk dikmesinin arkasında bağlanacak parça bulunamadı; bu dikmelerin ayağını elle bağlayın.");
        }

        private static string PlMat(RailRunContext ctx) { return string.IsNullOrEmpty(ctx.Params.RailingMountPlateMaterial) ? ctx.PostMat : ctx.Params.RailingMountPlateMaterial; }
        private static string PlCls(RailRunContext ctx) { return string.IsNullOrEmpty(ctx.Params.RailingMountPlateClass) ? "3" : ctx.Params.RailingMountPlateClass; }
        private static string PlName(RailRunContext ctx) { return string.IsNullOrEmpty(ctx.Params.RailingMountPlateName) ? "KORK_PL" : ctx.Params.RailingMountPlateName; }
        private static string PlPre(RailRunContext ctx) { return string.IsNullOrEmpty(ctx.Params.RailingMountPlatePartPrefix) ? "KPL" : ctx.Params.RailingMountPlatePartPrefix; }

        private static ContourPlateSpec AddPlate(RailRunContext ctx, Point3 c, Vector3 a, double ha, Vector3 b, double hb, double thk, string suffix, string tag)
        {
            ContourPlateSpec pl = RailingHelpers.Plate(ctx, c, a, ha, b, hb, thk, PlMat(ctx), PlName(ctx) + suffix, PlPre(ctx),
                Math.Max(1, ctx.Params.RailingMountPlatePartStart), PlCls(ctx), tag);
            ctx.Result.Plates.Add(pl);
            return pl;
        }

        public static double PlateThk(StairParameters p) { return p.RailingMountPlateThickness > 0 ? p.RailingMountPlateThickness : 10.0; }

        /// <summary>Dikme burada gercekten baglanabilir ve ustteki basamaga carpmaz mi?</summary>
        public static bool Fits(RailRunContext ctx, PostPlacement pp)
        {
            StairParameters p = ctx.Params;
            RailingMountType mount = pp.IsLanding ? ctx.LandingMount : ctx.FlightMount;
            double zBot;
            if (RailingHelpers.IsSideMount(mount))
            {
                bool plated = mount != RailingMountType.SideWelded && mount != RailingMountType.TreadSideMounted;
                double gap, t, w = plated ? Math.Max(p.RailingMountPlateWidth * 0.375, ctx.PostRun / 2.0 + 5.0) : ctx.PostRun / 2.0;
                HostFace f = MountHosts.Find(ctx.Hosts, pp.P, pp.Out, mount != RailingMountType.TreadSideMounted, w, ctx.PostLat / 2.0 + (plated ? PlateThk(p) : 0.0), Math.Max(250.0, ctx.Lateral * 0.35), out gap, out t);
                if (f == null) return false;
                if (!f.IsStringer && ctx.OnInsetStringer) return false;
                // Limonun kesilen ucunda plakaya/kola yer yoksa dikme biraz iceri kayar
                double lo, hi, ph, pw;
                f.ZRange(t - w, t + w, out lo, out hi);
                if (plated) return !f.IsStringer || hi - lo >= Math.Min(60.0, p.RailingMountPlateLength > 0 ? p.RailingMountPlateLength : 160.0);
                if (!f.IsStringer || gap - ctx.PostLat / 2.0 <= ArmFrom) return true;
                BetweenFlanges(f, t, ref lo, ref hi);
                ProfileDimensionParser.Parse(ctx.PostProf, out ph, out pw);
                return hi - lo >= (IsTubePost(ctx) ? (Math.Abs(pw - ctx.LeafRun) > 0.1 ? pw : ph) : 50.0);
            }
            string cover; double m = 0;
            zBot = SurfaceZ(ctx, pp, out cover);
            if (p.StringerType == StringerType.PlateStraight && ctx.Lateral >= p.StairWidth / 2.0) EdgeTop(ctx, pp, ref zBot, ref m);
            foreach (BeamSpec b in ctx.Result.Beams)
            {
                bool frame = b.Role >= BeamRole.TreadFront && b.Role <= BeamRole.LandingStiffener || b.Role == BeamRole.Generic;
                if (!frame || b.Start.Z < zBot + 3.0) continue;
                double h, w;
                RailingHelpers.VerticalAndSide(b.Profile, b.Rotation, out h, out w);
                if (b.Start.Z - h > pp.RailZ) continue;
                Vector3 d = (b.End - b.Start).Normalized(), l = new Vector3(-d.Y, d.X, 0), v = pp.P - b.Start;
                double t = MountHosts.Dot(v, d), c = b.PlanePosition == BeamPlane.Left ? w / 2.0 : (b.PlanePosition == BeamPlane.Right ? -w / 2.0 : 0.0);
                double a = Math.Abs(MountHosts.Dot(d, pp.Run)), o = Math.Abs(MountHosts.Dot(d, pp.Out));
                double across = (ctx.PostLat * a + ctx.PostRun * o) / 2.0, along = (ctx.PostRun * a + ctx.PostLat * o) / 2.0;
                if (t > -along - 2.0 && t < b.Start.DistanceTo(b.End) + along + 2.0 && Math.Abs(MountHosts.Dot(v, l) - c) < w / 2.0 + across + 2.0) return false;
            }
            return true;
        }

        private static bool Side(RailRunContext ctx, PostPlacement pp, RailingMountType mount, string tag, out double zBot)
        {
            StairParameters p = ctx.Params;
            bool plated = mount == RailingMountType.SideBoltedPlate || mount == RailingMountType.SideStandoffBracket || mount == RailingMountType.SideBracketAngle;
            double thk = plated ? PlateThk(p) : 0.0;
            double halfLat = ctx.PostLat / 2.0;
            double halfW = (plated ? (p.RailingMountPlateWidth > 0 ? p.RailingMountPlateWidth : 100.0) : ctx.PostRun) / 2.0;
            var up = new Vector3(0, 0, 1);

            double gap, t;
            HostFace f = null;
            // Yuz dar ya da kesikse plaka daraltilir
            foreach (double k in new[] { 1.0, 0.75, 0.5, 0.3 })
            {
                double w = plated ? Math.Max(halfW * k, ctx.PostRun / 2.0 + 5.0) : halfW * k;
                f = MountHosts.Find(ctx.Hosts, pp.P, pp.Out, mount != RailingMountType.TreadSideMounted, w, halfLat + thk, Math.Max(250.0, ctx.Lateral * 0.35), out gap, out t);
                if (f == null) continue;
                double lo, hi;
                f.ZRange(t - w, t + w, out lo, out hi);
                if (plated && f.IsStringer && hi - lo < 60.0 && k > 0.3)
                {
                    // Limonun sivri ucunda dar plaka daha yuksek bir yuze oturur
                    double lo2, hi2, w2 = Math.Max(halfW * 0.375, ctx.PostRun / 2.0 + 5.0);
                    if (w2 < w - 1.0 && f.ZRange(t - w2, t + w2, out lo2, out hi2) && hi2 - lo2 > hi - lo + 5.0) { w = w2; lo = lo2; hi = hi2; }
                }
                halfW = w;
                Point3 face = new Point3(pp.P.X, pp.P.Y, 0) + pp.Out * -gap;

                if (!plated)
                {
                    zBot = f.IsStringer ? lo + Math.Min(10.0, (hi - lo) * 0.1) : lo;
                    if (gap - halfLat > ArmFrom) zBot = Arm(ctx, pp, f, t, face, gap, lo, hi, tag);
                    else if (gap - halfLat > 2.0) Bridge(ctx, pp, pp.Out, face, gap - halfLat, lo, hi, tag);
                    return true;
                }

                double len = Math.Min(p.RailingMountPlateLength > 0 ? p.RailingMountPlateLength : 160.0, hi - lo);
                double zc = Math.Max(lo + len / 2.0, Math.Min(hi - len / 2.0, pp.P.Z - p.RailingPostDrop * 0.55));
                Point3 c = new Point3(face.X, face.Y, zc) + pp.Out * (thk / 2.0);
                AddPlate(ctx, c, pp.Run, w, up, len / 2.0, thk, "", tag);
                if (!f.IsHollow)
                    RailingHelpers.EmitBolts(p, c, pp.Run, up, w, len / 2.0, ProfileRotation.Front, tag, f.Tag, thk + 45.0, ctx.Result);

                double air = gap - thk - halfLat;
                Point3 plateFace = face + pp.Out * thk;
                if (mount == RailingMountType.SideBracketAngle && air > 2.0)
                    AddPlate(ctx, new Point3(plateFace.X, plateFace.Y, zc) + pp.Out * (air / 2.0), pp.Out, air / 2.0, up, len / 2.0, thk, "_KS", null);
                else if (air > ArmFrom)
                {
                    zBot = Arm(ctx, pp, null, 0, plateFace, air + halfLat, zc - len / 2.0, zc + len / 2.0, null);
                    return true;
                }
                else if (air > 2.0)
                    Bridge(ctx, pp, pp.Out, plateFace, air, zc - len / 2.0, zc + len / 2.0, null);
                zBot = zc - len / 2.0;
                return true;
            }
            zBot = pp.P.Z - Math.Max(0.0, p.RailingPostDrop);
            return false;
        }

        private static bool IsTubePost(RailRunContext ctx) { return MountHosts.IsHollowProfile(ctx.PostProf) && ctx.Params.RailingPostStyle != RailingPostStyle.TwinFlatBar; }

        /// <summary>Kolun kaynaklanabilecegi dusey aralik: egik kiriste flans, egimle birlikte daha cok yer kaplar.</summary>
        private static void BetweenFlanges(HostFace f, double t, ref double lo, ref double hi)
        {
            if (f.WebDepth <= 0) return;
            double a, b, a2, b2, slope = 0;
            if (f.ZRange(t, out a, out b) && f.ZRange(t + 10.0, out a2, out b2)) slope = (b2 - b) / 10.0;
            double fl = f.Flange * Math.Sqrt(1.0 + slope * slope) + 2.0;
            lo += fl; hi -= fl;
        }

        private const double ArmFrom = 12.0; // bundan genis boslugu sac degil kol kapatir

        /// <summary>
        /// Limon iceride kaldiginda dikmeyi tasiyan yatay kol: boru dikmede ayni profilden, lamada dik sac.
        /// I kesitte flans uclarinin arasindan gecip govdeye dayanir. Donus: kolun (dikmenin) alt kotu.
        /// </summary>
        private static double Arm(RailRunContext ctx, PostPlacement pp, HostFace f, double t, Point3 face, double gap, double lo, double hi, string tag)
        {
            double back = f != null ? f.WebDepth : 0.0;
            if (f != null) BetweenFlanges(f, t, ref lo, ref hi);
            double zc = (lo + hi) / 2.0;
            Vector3 up = new Vector3(0, 0, 1);
            bool tube = IsTubePost(ctx);
            double h, w;
            ProfileDimensionParser.Parse(ctx.PostProf, out h, out w);
            bool turned = Math.Abs(w - ctx.LeafRun) > 0.1; // kolun eni dikmenin hat boyunca eni
            double high = turned ? w : h;
            if (tube && high <= hi - lo + 0.5)
            {
                double end = gap - (RailingHelpers.IsRound(ctx.PostProf) ? 0.0 : ctx.PostLat / 2.0); // boru dikmeye oyularak oturur
                Point3 o = new Point3(face.X, face.Y, zc);
                ctx.Result.Beams.Add(new BeamSpec
                {
                    Start = o + pp.Out * -back, End = o + pp.Out * end,
                    Profile = ctx.PostProf, Material = ctx.PostMat, Name = "KORK_KOL", PartPrefix = ctx.PostPre, PartStartNumber = ctx.PostNo,
                    AssemblyPrefix = ctx.AsmPrefix, AssemblyStartNumber = ctx.AsmStart, Class = ctx.PostCls,
                    PlanePosition = BeamPlane.Middle, DepthPosition = BeamDepth.Middle, Rotation = turned ? ProfileRotation.Front : ProfileRotation.Top,
                    CheckDir = pp.Run, CheckExtent = ctx.LeafRun, Role = BeamRole.RailingBracket, AssemblyGroup = ctx.AsmGroup, PartTag = tag
                });
                return zc - high / 2.0;
            }
            // Cift lamada sac iki lamanin arasina girer, tekte arkasina dayanir
            bool between = ctx.Params.RailingPostStyle == RailingPostStyle.TwinFlatBar && ctx.LeafRun < ctx.LeafLat;
            double thk = between ? Math.Max(4.0, ctx.Params.RailingTwinGap) : Math.Max(8.0, PlateThk(ctx.Params));
            double half = Math.Min(60.0, (hi - lo) / 2.0), len = back + gap + (between ? ctx.PostLat / 2.0 : -ctx.PostLat / 2.0);
            AddPlate(ctx, new Point3(face.X, face.Y, zc) + pp.Out * (len / 2.0 - back), pp.Out, len / 2.0, up, half, thk, "_KOL", tag);
            return zc - half;
        }

        /// <summary>Yuz ile dikme arasindaki boslugu kapatan iki yatay sac.</summary>
        private static void Bridge(RailRunContext ctx, PostPlacement pp, Vector3 dir, Point3 from, double len, double lo, double hi, string tag)
        {
            double thk = Math.Min(PlateThk(ctx.Params), Math.Max(4.0, (hi - lo) / 4.0));
            double inset = Math.Min(30.0, (hi - lo) * 0.25);
            double half = Math.Max(20.0, ctx.PostRun / 2.0);
            int k = 0;
            foreach (double z in new[] { lo + inset, hi - inset })
                AddPlate(ctx, new Point3(from.X, from.Y, z) + dir * (len / 2.0), dir, len / 2.0, pp.Run, half, thk, "_T", tag == null ? null : tag + "_" + (k++));
        }

        /// <summary>Ustten baglanti: basamak/sahanlik ustune ya da duz yan sacin (egimli) ust kenarina.</summary>
        private static void Top(RailRunContext ctx, PostPlacement pp, RailingMountType mount, string tag, out double zBot, out Vector3 cutDir)
        {
            StairParameters p = ctx.Params;
            bool onEdge = p.StringerType == StringerType.PlateStraight && ctx.Lateral >= p.StairWidth / 2.0;
            string coverTag;
            double surf = SurfaceZ(ctx, pp, out coverTag);
            cutDir = pp.Run;
            if (ctx.Standalone) cutDir = new Vector3(pp.Run.X, pp.Run.Y, RailPath.SlopeAt(ctx.Path.Line(0, 0), pp.S)).Normalized(); // rampada ayak doseme egiminde
            if (onEdge)
            {
                double m = pp.IsLanding ? 0.0 : RailPath.SlopeAt(ctx.Path.Line(0, 0), pp.S);
                surf = pp.P.Z + RailingHelpers.PlateLift(p, m);
                if (EdgeTop(ctx, pp, ref surf, ref m)) cutDir = new Vector3(pp.Run.X, pp.Run.Y, m).Normalized();
                else { onEdge = false; surf = SurfaceZ(ctx, pp, out coverTag); } // burada yan sac yok: sahanlik kenari
            }
            zBot = surf;
            if (!onEdge && coverTag == null && !StandsOnFrame(ctx, pp, surf, mount == RailingMountType.TopBasePlate) && InnerWeld(ctx, pp, tag, ref zBot)) return;
            if (mount != RailingMountType.TopBasePlate) return;

            double thk = PlateThk(p);
            double halfL = (p.RailingMountPlateLength > 0 ? p.RailingMountPlateLength : 160.0) / 2.0, halfW = (p.RailingMountPlateWidth > 0 ? p.RailingMountPlateWidth : 100.0) / 2.0;
            if (!onEdge && !pp.IsLanding) halfL = Math.Min(halfL, (ctx.Plan.RiserInfo.ActualGoing + p.TreadNosing) / 2.0 - 5.0);
            Vector3 nrm = Vector3.Cross(pp.Run, new Vector3(0, 0, 1));
            nrm = Vector3.Cross(nrm, cutDir); if (nrm.Z < 0) nrm = nrm * -1.0;
            Point3 c = new Point3(pp.P.X, pp.P.Y, surf) + nrm * (thk / 2.0);
            AddPlate(ctx, c, cutDir, halfL, pp.Out, halfW, thk, "", tag);
            zBot = surf + thk / Math.Max(0.2, nrm.Z);
            if (p.RailingTopBaseCover)
                AddPlate(ctx, new Point3(pp.P.X, pp.P.Y, surf) + nrm * (thk + 1.5), cutDir, halfL + 8.0, pp.Out, halfW + 8.0, 3.0, "_ROZET", null);
            // Alt parca sac ise delinir; yan sacin ince ust kenarina ya da cerceve borusuna civata oturmaz, kaynaklanir
            if (coverTag != null && !onEdge)
                RailingHelpers.EmitBolts(p, c, cutDir, pp.Out, halfL, halfW, ProfileRotation.Top, tag, coverTag, thk + 35.0, ctx.Result);
        }

        /// <summary>Duz yan sac: dikmenin altindaki sac kenarinin kotu ve egimi.</summary>
        private static bool EdgeTop(RailRunContext ctx, PostPlacement pp, ref double surf, ref double slope)
        {
            double best = double.MinValue;
            foreach (HostFace f in ctx.Hosts)
            {
                if (!f.IsStringer || MountHosts.Dot(f.Normal, pp.Out) < 0.999) continue;
                if (Math.Abs(MountHosts.Dot(pp.P - f.Origin, f.Normal)) > Math.Max(1.0, ctx.Params.PlateThickness) + 1.0) continue;
                double t = MountHosts.Dot(pp.P - f.Origin, f.Along), lo, hi, lo2, hi2;
                if (!f.ZRange(t, out lo, out hi) || Math.Abs(hi - surf) > 900.0 || hi <= best) continue;
                best = hi; surf = hi; slope = 0;
                double d = 10.0 * MountHosts.Dot(f.Along, pp.Run);
                if (f.ZRange(t + d, out lo, out hi2)) slope = (hi2 - hi) / 10.0;
                else if (f.ZRange(t - d, out lo2, out hi2)) slope = (hi - hi2) / 10.0;
            }
            return best > double.MinValue;
        }

        /// <summary>Kaplama saci yoksa dikmenin altinda cerceve profili var mi?</summary>
        private static bool StandsOnFrame(RailRunContext ctx, PostPlacement pp, double z, bool basePlate)
        {
            if (!pp.IsLanding && ctx.Params.TreadType == TreadType.UBentPlate) return true;
            foreach (BeamSpec b in ctx.Result.Beams)
            {
                if ((b.Role < BeamRole.TreadFront || b.Role > BeamRole.LandingStiffener) && b.Role != BeamRole.Generic || Math.Abs(b.Start.Z - z) > 12.0) continue;
                double h, w;
                RailingHelpers.VerticalAndSide(b.Profile, b.Rotation, out h, out w);
                Vector3 d = (b.End - b.Start).Normalized(), l = new Vector3(-d.Y, d.X, 0), v = pp.P - b.Start;
                double t = MountHosts.Dot(v, d);
                if (t < 0 || t > b.Start.DistanceTo(b.End)) continue;
                double c = b.PlanePosition == BeamPlane.Left ? w / 2.0 : (b.PlanePosition == BeamPlane.Right ? -w / 2.0 : 0.0);
                double half = Math.Abs(MountHosts.Dot(d, pp.Run)) > 0.7 ? ctx.PostLat / 2.0 : ctx.PostRun / 2.0;
                if (basePlate && w >= 15.0) half = Math.Max(half, ctx.Params.RailingMountPlateWidth / 2.0); // ince sac kenarina taban plakasi basmaz
                if (Math.Abs(MountHosts.Dot(v, l) - c) < w / 2.0 + half - 1.0) return true;
            }
            return false;
        }

        /// <summary>Kaplamasiz sahanlikta dikme ince kenar sacinin ic yuzune iner ve oraya kaynaklanir.</summary>
        private static bool InnerWeld(RailRunContext ctx, PostPlacement pp, string tag, ref double zBot)
        {
            double gap, t, lo, hi, halfLat = ctx.PostLat / 2.0;
            Vector3 inn = pp.Out * -1.0;
            HostFace f = MountHosts.Find(ctx.Hosts, pp.P, inn, false, ctx.PostRun / 2.0, halfLat, 250.0, out gap, out t);
            if (f == null) return false;
            f.ZRange(t - ctx.PostRun / 2.0, t + ctx.PostRun / 2.0, out lo, out hi);
            double bot = Math.Max(lo, hi - 120.0);
            if (gap - halfLat > 2.0) Bridge(ctx, pp, inn, new Point3(pp.P.X, pp.P.Y, 0) + inn * -gap, gap - halfLat, bot, hi, tag);
            zBot = bot;
            return true;
        }

        /// <summary>Noktanin altindaki basamak/sahanlik ust kotu.</summary>
        public static double SurfaceZ(RailRunContext ctx, PostPlacement pp, out string coverTag)
        {
            coverTag = null;
            Point3 q = pp.P;
            double z = pp.P.Z;
            if (ctx.Standalone) { coverTag = "FLOOR"; return z; }
            FlightSegment fl; double x;
            RailSpan sp = ctx.Path.SpanAt(pp.S);
            if (sp.IsLanding) z = sp.Level;
            else if (RailingPostPlanner.OnFlight(ctx.Plan, q, pp.Run, ctx.Lateral, out fl, out x))
                z = fl.Origin.Z + (Math.Max(0, Math.Min(fl.TreadCount - 1, (int)Math.Floor((x + ctx.Params.TreadNosing) / fl.Going))) + 1) * fl.RiserHeight;
            else
            {
                double best = double.MaxValue;
                foreach (WinderStep w in ctx.Plan.Winders)
                {
                    double d = DistToPolygon(w.Polygon, q);
                    if (d < best - 0.1) { best = d; z = w.TopZ; }
                }
            }
            foreach (ContourPlateSpec c in ctx.Result.Plates)
            {
                if (c.PartTag == null || !c.PartTag.StartsWith("CVR_") || Math.Abs(c.Points[0].Z - z) > 1.0) continue;
                if (DistToPolygon(c.Points, q) < 0.01) { coverTag = c.PartTag; break; }
            }
            return z;
        }

        private static double DistToPolygon(List<Point3> poly, Point3 q)
        {
            bool inside = false; double best = double.MaxValue;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                Point3 a = poly[j], b = poly[i];
                if ((a.Y > q.Y) != (b.Y > q.Y) && q.X < (b.X - a.X) * (q.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
                double dx = b.X - a.X, dy = b.Y - a.Y, l2 = dx * dx + dy * dy;
                double t = l2 < 1e-6 ? 0 : Math.Max(0, Math.Min(1, ((q.X - a.X) * dx + (q.Y - a.Y) * dy) / l2));
                double ex = a.X + t * dx - q.X, ey = a.Y + t * dy - q.Y;
                best = Math.Min(best, Math.Sqrt(ex * ex + ey * ey));
            }
            return inside ? 0.0 : best;
        }

        private static void Post(RailRunContext ctx, PostPlacement pp, double zBot, Vector3 cutDir, int i)
        {
            StairParameters p = ctx.Params;
            double cos = 1.0 / Math.Sqrt(1.0 + pp.RailSlope * pp.RailSlope);
            // Yuvarlak kupestede dikme agzi boruya oyulur: boy eksene kadar. Kutu/lamada alt yuzde biter
            double zTop = pp.RailZ - (RailingHelpers.IsRound(ctx.TopProf) ? 0.0 : ctx.TopRailH / 2.0 / cos);
            if (ctx.Params.RailingRailMountStyle == RailingRailMountStyle.ButtBetweenPosts)
                zTop = pp.RailZ + ctx.TopRailH / 2.0 / cos + Math.Abs(pp.RailSlope) * ctx.PostRun / 2.0;
            if (zTop - zBot < 80.0) return;
            Vector3 railDir = ctx.Params.RailingRailMountStyle == RailingRailMountStyle.ButtBetweenPosts ? pp.Run : new Vector3(pp.Run.X, pp.Run.Y, pp.RailSlope).Normalized();

            var bot = new PlaneSpec { Origin = new Point3(pp.P.X, pp.P.Y, zBot), AxisX = cutDir, AxisY = pp.Out };
            var top = new PlaneSpec { Origin = new Point3(pp.P.X, pp.P.Y, zTop), AxisX = railDir, AxisY = pp.Out };
            string tag = "RL_POST_" + ctx.SideKey + "_" + i;
            if (p.RailingPostStyle != RailingPostStyle.TwinFlatBar) { Leaf(ctx, pp, new Vector3(0, 0, 0), zBot, zTop, bot, top, tag); return; }

            double g = Math.Max(4.0, p.RailingTwinGap);
            bool acrossRun = ctx.LeafRun < ctx.LeafLat; // lamalar ince yonde yan yana
            Vector3 dir = acrossRun ? pp.Run : pp.Out;
            double off = (g + Math.Min(ctx.LeafRun, ctx.LeafLat)) / 2.0;
            Leaf(ctx, pp, dir * -off, zBot, zTop, bot, top, tag + "_A");
            Leaf(ctx, pp, dir * off, zBot, zTop, bot, top, tag + "_B");
            Vector3 wide = acrossRun ? pp.Out : pp.Run;
            foreach (double z in new[] { zBot + 60.0, 0.5 * (zBot + zTop), zTop - 60.0 })
                ctx.Result.Plates.Add(RailingHelpers.Plate(ctx, new Point3(pp.P.X, pp.P.Y, z), wide, Math.Min(20.0, Math.Max(ctx.LeafRun, ctx.LeafLat) / 2.0), new Vector3(0, 0, 1), 20.0, g,
                    ctx.PostMat, ctx.PostName + "_TKZ", ctx.PostPre, ctx.PostNo, ctx.PostCls, null));
        }

        private static void Leaf(RailRunContext ctx, PostPlacement pp, Vector3 shift, double zBot, double zTop, PlaneSpec bot, PlaneSpec top, string tag)
        {
            bool isMain = !ctx.IsMainPlaced;
            Point3 q = pp.P + shift;
            // Tekla'da dusey parcanin donmesi dunya eksenine goredir: Y yonundeki kolda kesit ayrica 90 derece doner
            bool alongY = Math.Abs(pp.Run.Y) > 0.5;
            if (ctx.Standalone) alongY = Math.Abs(pp.Run.Y) > Math.Abs(pp.Run.X);
            ctx.Result.Beams.Add(new BeamSpec
            {
                Start = new Point3(q.X, q.Y, zBot - 40.0),
                End = new Point3(q.X, q.Y, zTop + 40.0),
                Profile = ctx.PostProf, Material = ctx.PostMat, Name = ctx.PostName,
                PartPrefix = ctx.PostPre, PartStartNumber = ctx.PostNo,
                AssemblyPrefix = ctx.AsmPrefix, AssemblyStartNumber = ctx.AsmStart, Class = ctx.PostCls,
                PlanePosition = BeamPlane.Middle, DepthPosition = BeamDepth.Middle,
                Rotation = (ProfileRotation)(((int)ctx.Params.RailingPostRotation + (alongY ? 0 : 1)) % 4),
                CheckDir = pp.Run, CheckExtent = ctx.LeafRun, RotationOffset = RailingHelpers.Skew(pp.Run),
                Role = BeamRole.RailingPost, StartFitting = bot, EndFitting = top,
                AssemblyGroup = ctx.AsmGroup, IsGroupMainPart = isMain,
                ParentAssemblyGroup = isMain ? ctx.ParentGroup : null, ConnectAsSubAssembly = isMain && ctx.AsSubAsm,
                PartTag = tag
            });
            ctx.IsMainPlaced = true;
        }
    }
}
