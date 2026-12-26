using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;

namespace StairCore.Engines.Railing
{
    /// <summary>
    /// Dikme yerleri. Once sabit yerler (hat uclari, koselerin iki yani, sahanlik kenarlari), sonra aralar secilen moda gore bolunur.
    /// Koseye dikme konmaz: orada arkasinda baglanacak yuz yoktur.
    /// </summary>
    internal static class RailingPostPlanner
    {
        public static List<PostPlacement> Plan(RailRunContext ctx, bool brackets)
        {
            StairParameters p = ctx.Params;
            RailPath r = ctx.Path;
            bool side = RailingHelpers.IsSideMount(ctx.FlightMount);
            double plateRun = p.RailingMountPlateWidth > 0 ? p.RailingMountPlateWidth : 100.0;
            if (ctx.FlightMount == RailingMountType.TopBasePlate) plateRun = p.RailingMountPlateLength > 0 ? p.RailingMountPlateLength : 160.0;
            if (ctx.FlightMount == RailingMountType.TopWelded || ctx.FlightMount == RailingMountType.SideWelded || ctx.FlightMount == RailingMountType.TreadSideMounted) plateRun = ctx.PostRun;
            double over = Math.Max(0.0, ctx.Lateral - p.StairWidth / 2.0);
            double edge = plateRun / 2.0 + 15.0;
            double cornerOut = brackets ? 150.0 : Math.Max(80.0, over + plateRun / 2.0 + 10.0);
            double cornerIn = brackets ? 150.0 : Math.Max(80.0, plateRun / 2.0 + 10.0 - over); // ic kosede yuz hattin otesine uzanir
            double corner = cornerOut;

            // Basamaga oturan dikmeler basamak ortasina gelir: hepsi ayni boyda cikar
            bool onTread = !brackets && (ctx.FlightMount == RailingMountType.TreadSideMounted || (side && p.StringerType == StringerType.Monocoque) || (!side && ctx.Lateral < p.StairWidth / 2.0));
            if (onTread)
            {
                r.A = SnapToTread(ctx, r.A);
                r.B = SnapToTread(ctx, r.B);
            }

            else if (side && !brackets && !ctx.Standalone)
            {
                // Uc dikmeleri once yerine oturur, aralar sonra bolunur: aralik esit kalir, kupeste de oradan baslar
                r.A = FitEnd(ctx, r.A, 1);
                r.B = FitEnd(ctx, r.B, -1);
            }

            var fix = new List<double> { r.A, r.B };
            var cuts = new List<double>();
            for (int i = 1; i < r.VS.Count - 1; i++) cuts.Add(r.VS[i]);
            foreach (double c in cuts)
            {
                if (r.IsGuarded(c - 1.0, c + 1.0) || brackets) 
                {
                    double k = MountHosts.Dot(r.OutAt(c - 1.0), r.DirAt(c + 1.0)) > 0 ? cornerIn : cornerOut;
                    if (!brackets)
                    {
                        // Donus acisina gore: yandan baglantida kenarin kosesi, taban plakasinda komsu plaka serbest kalir
                        double cos = Math.Max(-0.9, Math.Min(1.0, MountHosts.Dot(r.DirAt(c - 1.0), r.DirAt(c + 1.0)))), tan = Math.Sqrt((1.0 - cos) / (1.0 + cos));
                        double lateral = ctx.FlightMount == RailingMountType.TopBasePlate ? Math.Max(0.0, p.RailingMountPlateWidth) / 2.0 : (k == cornerIn ? -over : over);
                        k = Math.Max(80.0, plateRun / 2.0 + 10.0 + lateral * tan);
                    }
                    fix.Add(c - k); fix.Add(c + k);
                }
            }
            for (int i = 0; i < r.Spans.Count; i++)
            {
                RailSpan sp = r.Spans[i];
                if (!sp.IsLanding) continue;
                if (sp.Guard)
                {
                    if (i > 0 && !Near(cuts, sp.S0, corner + 100.0)) fix.Add(sp.S0 + edge);
                    if (i < r.Spans.Count - 1 && !Near(cuts, sp.S1, corner + 100.0)) fix.Add(sp.S1 - Math.Max(0.0, p.TreadNosing) - edge);
                }
                else if (!brackets)
                {
                    if (i > 0) fix.Add(onTread ? SnapToTread(ctx, sp.S0 - 1.0) : sp.S0 - edge);
                    if (i < r.Spans.Count - 1) fix.Add(onTread ? SnapToTread(ctx, sp.S1 + 1.0) : sp.S1 + edge);
                }
            }
            // Deveboynunun altina dikme: kenar dikmesi oraya kayar, aralik iki yanda duz kalir
            if (!brackets)
                for (int i = 0; i < ctx.TopLine.Count - 1; i++)
                {
                    double j = ctx.TopLine[i].S;
                    if (ctx.TopLine[i + 1].S - j > 0.5 || r.IsCorner(j) || !r.IsGuarded(j - 1.0, j + 1.0)) continue;
                    if (Near(cuts, j, corner + 100.0)) continue;
                    fix.RemoveAll(s => Math.Abs(s - j) < 250.0 && s > r.A + 0.1 && s < r.B - 0.1);
                    fix.Add(j);
                }
            // Kupestenin kirildigi yere dikme: kayitlar dikme dibinde kucuk parcaya bolunmez
            if (side && !brackets && !onTread && p.RailingTransitionMode != RailingTransitionMode.VerticalGooseneck)
                for (int i = 1; i < ctx.TopLine.Count - 1; i++)
                {
                    double j = ctx.TopLine[i].S;
                    if (j - ctx.TopLine[i - 1].S < 0.5 || ctx.TopLine[i + 1].S - j < 0.5) continue; // sicrama
                    if (r.IsCorner(j) || !r.IsGuarded(j - 1.0, j + 1.0) || Near(cuts, j, corner + 100.0) || j < r.A + 150.0 || j > r.B - 150.0) continue;
                    if (fix.RemoveAll(s => Math.Abs(s - j) < 300.0 && s > r.A + 0.1 && s < r.B - 0.1 && !Near(cuts, s, corner + 5.0)) > 0) fix.Add(j);
                }
            if (!brackets) for (int i = 0; i < fix.Count; i++) fix[i] = ClearOfEdges(r, fix[i], edge, p.TreadNosing);
            fix.RemoveAll(s => s < r.A - 0.1 || s > r.B + 0.1);
            fix.Sort();
            Thin(r, fix, brackets ? 200.0 : 120.0);

            var all = new List<double>();
            for (int i = 0; i < fix.Count; i++)
            {
                all.Add(fix[i]);
                if (i == fix.Count - 1) break;
                double a = fix[i], b = fix[i + 1];
                if (r.HasCornerBetween(a, b) || !r.IsGuarded(a, b)) continue;
                RailSpan sp = r.SpanAt(0.5 * (a + b));
                foreach (double s in Divide(p, a, b, sp.IsLanding, ctx.Plan.RiserInfo.ActualGoing))
                    all.Add(onTread && !sp.IsLanding ? SnapToTread(ctx, s) : (brackets ? s : ClearOfEdges(r, s, edge, p.TreadNosing)));
            }
            all.Sort();
            Thin(r, all, 60.0);

            List<SZ> pitch = r.Line(0, 0);
            var posts = new List<PostPlacement>();
            for (int i = 0; i < all.Count; i++)
            {
                double s = all[i];
                if (!brackets) s = Settle(ctx, pitch, all, i);
                posts.Add(At(ctx, pitch, s));
            }
            return posts;
        }

        private static PostPlacement At(RailRunContext ctx, List<SZ> pitch, double s)
        {
            RailPath r = ctx.Path;
            double railZ = RailPath.ZAt(ctx.TopLine, s), slope = RailPath.SlopeAt(ctx.TopLine, s);
            if (RailPath.HasJump(ctx.TopLine, s - 2.5, s + 2.5))
            {
                // Deveboynu dikmesi: iki yanindaki kupeste farkli kotta; arasina kaynakli tipte dikme usttekine kadar cikar
                slope = 0;
                if (ctx.Params.RailingRailMountStyle == RailingRailMountStyle.ButtBetweenPosts)
                    railZ = Math.Max(RailPath.ZAt(ctx.TopLine, s - 1.5), RailPath.ZAt(ctx.TopLine, s + 1.5));
            }
            return new PostPlacement
                {
                    S = s,
                    P = r.At(s, 0, RailPath.ZAt(pitch, s)),
                    Out = r.OutAt(s),
                    Run = r.DirAt(s),
                    IsLanding = r.SpanAt(s).IsLanding,
                    RailZ = railZ,
                    RailSlope = slope
                };
        }

        private static double FitEnd(RailRunContext ctx, double s0, int dir)
        {
            RailPath r = ctx.Path;
            List<SZ> pitch = r.Line(0, 0);
            for (double d = 0.0; d <= 250.0; d += 5.0)
            {
                double s = s0 + dir * d;
                if (s < r.A || s > r.B || r.HasCornerBetween(Math.Min(s, s0), Math.Max(s, s0))) break;
                if (RailingMountBuilder.Fits(ctx, At(ctx, pitch, s))) return s;
            }
            return s0;
        }

        /// <summary>Dikmenin arkasinda yuz yoksa ya da ayagi ustteki basamaga carpiyorsa en yakin uygun yere kaydirir.</summary>
        private static double Settle(RailRunContext ctx, List<SZ> pitch, List<double> all, int i)
        {
            double s0 = all[i];
            if (RailingMountBuilder.Fits(ctx, At(ctx, pitch, s0))) return s0;
            RailPath r = ctx.Path;
            for (double d = 10.0; d <= 200.0; d += 10.0)
                foreach (double s in new[] { s0 - d, s0 + d })
                {
                    if (s < r.VS[0] || s > r.VS[r.VS.Count - 1]) continue;
                    if (i > 0 && s - all[i - 1] < 80.0 || i < all.Count - 1 && all[i + 1] - s < 80.0) continue;
                    if (r.HasCornerBetween(Math.Min(s, s0), Math.Max(s, s0))) continue;
                    if (!RailingMountBuilder.Fits(ctx, At(ctx, pitch, s))) continue;
                    all[i] = s;
                    return s;
                }
            return s0;
        }

        /// <summary>Ayak, kol ile sahanligin birlestigi cizgiye denk gelirse bir tarafa kaydirilir; iki parcaya birden basmaz.</summary>
        private static double ClearOfEdges(RailPath r, double s, double edge, double nosing)
        {
            for (int i = 0; i < r.Spans.Count; i++)
            {
                RailSpan sp = r.Spans[i];
                if (!sp.IsLanding) continue;
                if (i > 0 && Math.Abs(s - sp.S0) < edge) return Move(r, s, s < sp.S0 ? sp.S0 - edge : sp.S0 + edge, s < sp.S0 ? sp.S0 + edge : sp.S0 - edge);
                double e = sp.S1 - Math.Max(0.0, nosing);
                if (i < r.Spans.Count - 1 && s > e - edge && s < sp.S1 + edge)
                    return Move(r, s, s < e ? e - edge : sp.S1 + edge, s < e ? sp.S1 + edge : e - edge);
            }
            return s;
        }

        private static double Move(RailPath r, double s, double near, double far)
        {
            foreach (double v in new[] { near, far })
            {
                double a = Math.Min(s, v), b = Math.Max(s, v);
                if (v >= r.A - 0.1 && v <= r.B + 0.1 && (b - a < 0.01 || !r.HasCornerBetween(a, b))) return v;
            }
            return s;
        }

        private static bool Near(List<double> cuts, double s, double d)
        {
            foreach (double c in cuts) if (Math.Abs(c - s) < d) return true;
            return false;
        }

        private static void Thin(RailPath r, List<double> v, double min)
        {
            for (int i = 1; i < v.Count; i++)
            {
                if (v[i] - v[i - 1] >= min) continue;
                if (r.HasCornerBetween(v[i - 1], v[i]) && v[i] - v[i - 1] > 100.0) continue;
                v.RemoveAt(i == v.Count - 1 && i > 1 ? i - 1 : i);
                i--;
            }
        }

        /// <summary>Hat noktasi bir basamagin uzerindeyse basamak ortasina tasir.</summary>
        private static double SnapToTread(RailRunContext ctx, double s)
        {
            RailPath r = ctx.Path;
            FlightSegment fl; double x;
            if (!OnFlight(ctx.Plan, r.At(s, 0, 0), r.DirAt(s), ctx.Lateral, out fl, out x)) return s;
            int i = Math.Max(0, Math.Min(fl.TreadCount - 1, (int)Math.Floor(x / fl.Going)));
            return s + (i + 0.5) * fl.Going - x;
        }

        public static bool OnFlight(StairLayoutPlan plan, Point3 q, Vector3 dir, double lat, out FlightSegment flight, out double x)
        {
            foreach (FlightSegment fl in plan.Flights)
            {
                if (MountHosts.Dot(fl.DirX, dir) < 0.99) continue;
                Vector3 d = new Vector3(q.X - fl.Origin.X, q.Y - fl.Origin.Y, 0);
                x = MountHosts.Dot(d, fl.DirX);
                if (Math.Abs(Math.Abs(MountHosts.Dot(d, fl.DirY)) - lat) > 5.0) continue;
                if (x < -60.0 || x > fl.RunLength + 1.0) continue;
                flight = fl;
                return true;
            }
            flight = null; x = 0;
            return false;
        }

        private static List<double> Divide(StairParameters p, double a, double b, bool landing, double going)
        {
            var v = new List<double>();
            double len = b - a;
            if (!landing && p.RailingPostSpacingMode == RailingPostSpacingMode.EveryNTreads)
            {
                double step = Math.Max(1, p.RailingPostEveryNTreads) * Math.Max(100.0, going);
                for (double d = step; d < len - Math.Max(150.0, going * 0.6); d += step) v.Add(a + d);
                return v;
            }
            if (!landing && p.RailingPostSpacingMode == RailingPostSpacingMode.ManualSpacingList)
            {
                List<double> list = RailingHelpers.ParseTeklaNumberList(p.RailingPostSpacingList);
                double acc = 0;
                foreach (double d in list)
                {
                    if (d <= 1.0) continue;
                    acc += d;
                    if (acc > len - 60.0) break;
                    v.Add(a + acc);
                }
                if (list.Count > 0) return v;
            }
            int n = Math.Max(1, (int)Math.Ceiling(len / Math.Max(200.0, p.RailingMaxPostSpacing) - 0.001));
            if (p.RailingPostSpacingMode == RailingPostSpacingMode.FixedCountPerRun)
                n = Math.Max(1, Math.Min(Math.Max(2, p.RailingFixedPostCount) - 1, (int)Math.Floor(len / 200.0)));
            for (int k = 1; k < n; k++) v.Add(a + len * k / n);
            return v;
        }
    }
}
