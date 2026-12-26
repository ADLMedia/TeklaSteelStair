using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;

namespace StairCore.Engines.Railing
{
    internal struct SZ
    {
        public double S, Z;
        public SZ(double s, double z) { S = s; Z = z; }
    }

    /// <summary>Korkuluk hattinin bir bolgesi: kol, sahanlik veya doner basamaklar.</summary>
    internal class RailSpan
    {
        public double S0, S1;
        public bool IsLanding;
        public bool Guard = true;        // false: yalniz kupeste gecer (dar kova donusu), dikme/dolgu/tekmelik yok
        public double Level;             // sahanlik kotu
        public FlightSegment Flight;     // kol ise
        public double XAtS0;             // S0 noktasinin kol yerel X degeri
        public List<SZ> Pitch;           // kol/doner: basamak burunlarindan gecen cizgi (ayni S'de iki nokta = dusey sicrama)
    }

    /// <summary>
    /// Bir taraftaki korkuluk hatti. Plan izi (V) ve hat boyunca kot cizgileri ayni S (plan uzunlugu) uzerinden tutulur;
    /// kupeste, ara kayit, dolgu ve dikme boylari hep ayni Line() hesabindan gelir, bu yuzden birbirini tutar.
    /// </summary>
    internal class RailPath
    {
        public readonly List<Point3> V = new List<Point3>();
        public readonly List<double> VS = new List<double>();
        public readonly List<RailSpan> Spans = new List<RailSpan>();
        public int SideSign;
        public RailingTransitionMode Transition;
        public double JumpInset; // deveboynu sahanlik kenarindan bu kadar iceride: altina dikme gelir
        public double A, B; // kullanilan aralik (baslangic/bitis ofsetinden sonra)

        public void AddVertex(double x, double y)
        {
            var q = new Point3(x, y, 0);
            if (V.Count > 0)
            {
                double d = V[V.Count - 1].DistanceTo(q);
                if (d < 1.0) return;
                VS.Add(VS[VS.Count - 1] + d);
            }
            else VS.Add(0.0);
            V.Add(q);
        }

        public double Length { get { return VS.Count > 0 ? VS[VS.Count - 1] : 0.0; } }

        public bool IsCorner(double s)
        {
            for (int i = 1; i < VS.Count - 1; i++) if (Math.Abs(VS[i] - s) < 0.5) return true;
            return false;
        }

        public bool HasCornerBetween(double a, double b)
        {
            for (int i = 1; i < VS.Count - 1; i++) if (VS[i] > a + 0.5 && VS[i] < b - 0.5) return true;
            return false;
        }

        private int SegmentAt(double s)
        {
            for (int i = 1; i < VS.Count - 1; i++) if (s < VS[i]) return i - 1;
            return VS.Count - 2;
        }

        public Vector3 DirAt(double s)
        {
            int i = SegmentAt(s);
            return (V[i + 1] - V[i]).Normalized();
        }

        public Vector3 OutAt(double s) { return OutOf(DirAt(s)); }

        private Vector3 OutOf(Vector3 d) { return new Vector3(-d.Y * SideSign, d.X * SideSign, 0); }

        /// <summary>Hat uzerindeki nokta; lateral &gt; 0 merdivenin disina dogru. Koselerde gonyeli ofset verir.</summary>
        public Point3 At(double s, double lateral, double z)
        {
            for (int i = 1; i < VS.Count - 1; i++)
                if (Math.Abs(VS[i] - s) < 0.5)
                {
                    Vector3 n1 = OutOf((V[i] - V[i - 1]).Normalized()), n2 = OutOf((V[i + 1] - V[i]).Normalized());
                    double k = 1.0 + n1.X * n2.X + n1.Y * n2.Y;
                    if (k < 0.05) break;
                    return new Point3(V[i].X + (n1.X + n2.X) / k * lateral, V[i].Y + (n1.Y + n2.Y) / k * lateral, z);
                }
            int g = SegmentAt(s);
            Vector3 d = (V[g + 1] - V[g]).Normalized(), n = OutOf(d);
            double t = s - VS[g];
            return new Point3(V[g].X + d.X * t + n.X * lateral, V[g].Y + d.Y * t + n.Y * lateral, z);
        }

        public RailSpan SpanAt(double s)
        {
            for (int i = 0; i < Spans.Count; i++) if (s <= Spans[i].S1 + 0.01) return Spans[i];
            return Spans[Spans.Count - 1];
        }

        public bool IsGuarded(double a, double b)
        {
            for (int i = 0; i < Spans.Count; i++)
                if (!Spans[i].Guard && Spans[i].S1 > a + 1.0 && Spans[i].S0 < b - 1.0) return false;
            return true;
        }

        private static double PitchAt(SZ a, SZ b, double s)
        {
            return a.Z + (b.Z - a.Z) / Math.Max(1e-6, b.S - a.S) * (s - a.S);
        }

        /// <summary>
        /// Kolda burun cizgisinin hFlight, sahanlikta doseme kotunun hLanding ustunden gecen cizgi.
        /// Gecisler secilen moda gore: egimlerin kesistigi yer, dikey deveboynu veya sabit yukseklik.
        /// Yer yoksa (ic kose) dusey sicrama olusur.
        /// </summary>
        public List<SZ> Line(double hFlight, double hLanding)
        {
            if (Transition == RailingTransitionMode.UniformHeight) hLanding = hFlight;
            var o = new List<SZ>();
            for (int i = 0; i < Spans.Count; i++)
            {
                RailSpan sp = Spans[i];
                if (!sp.IsLanding)
                {
                    for (int k = 0; k < sp.Pitch.Count; k++) o.Add(new SZ(sp.Pitch[k].S, sp.Pitch[k].Z + hFlight));
                    continue;
                }
                RailSpan prev = i > 0 ? Spans[i - 1] : null, next = i < Spans.Count - 1 ? Spans[i + 1] : null;
                double firstCorner = sp.S1, lastCorner = sp.S0;
                for (int k = 1; k < VS.Count - 1; k++)
                    if (VS[k] > sp.S0 - 1.0 && VS[k] < sp.S1 + 1.0) { firstCorner = Math.Min(firstCorner, VS[k]); lastCorner = Math.Max(lastCorner, VS[k]); }

                double top = sp.Level + hLanding;
                double kneeOut = double.NaN, sOut = sp.S1, zOut = top, slopeOut = 0; SZ pOut = new SZ();
                if (next != null)
                {
                    pOut = next.Pitch[0];
                    slopeOut = (next.Pitch[1].Z - pOut.Z) / Math.Max(1e-6, next.Pitch[1].S - pOut.S);
                    double atLimit = pOut.Z + hFlight + slopeOut * (lastCorner - pOut.S);
                    // Ic kosede ikinci kolun kupestesi sahanliktakinden biraz yuksek baslar: sahanligi o kota al, kucuk basamak olusmasin
                    if (atLimit > top && atLimit - top <= 100.0) top = atLimit;
                    double sMeet = Transition == RailingTransitionMode.VerticalGooseneck
                        ? pOut.S + (sp.Level - pOut.Z) / slopeOut
                        : pOut.S + (top - pOut.Z - hFlight) / slopeOut;
                    sOut = Math.Max(lastCorner, sMeet);
                    zOut = pOut.Z + hFlight + slopeOut * (sOut - pOut.S);
                    if (Transition == RailingTransitionMode.VerticalGooseneck && sMeet - JumpInset > lastCorner + JumpInset)
                    {
                        kneeOut = sMeet; sOut = sMeet - JumpInset; zOut = sp.Level + hFlight;
                    }
                }
                double sIn = sp.S0, zIn = top, slopeIn = 0; SZ pIn = new SZ();
                if (prev != null)
                {
                    pIn = prev.Pitch[prev.Pitch.Count - 1];
                    SZ q = prev.Pitch[prev.Pitch.Count - 2];
                    slopeIn = (pIn.Z - q.Z) / Math.Max(1e-6, pIn.S - q.S);
                    if (Transition == RailingTransitionMode.VerticalGooseneck && firstCorner >= pIn.S)
                    {
                        sIn = Math.Min(firstCorner, Math.Max(sp.S0, pIn.S) + JumpInset);
                        zIn = pIn.Z + hFlight;
                    }
                    else
                    {
                        sIn = Math.Min(firstCorner, pIn.S + (top - pIn.Z - hFlight) / (Math.Abs(slopeIn) < 1e-6 ? 1e-6 : slopeIn));
                        zIn = pIn.Z + hFlight + slopeIn * (sIn - pIn.S);
                        o.RemoveAt(o.Count - 1); // burun cizgisinin ucu; egim kesisime kadar ayni dogrultuda gider
                    }
                }
                if (prev != null && next != null && sIn > sOut)
                {
                    // Sahanlik iki gecise yetmeyecek kadar kisa: iki egim ortada bulusur
                    double m = 0.5 * (sIn + sOut);
                    o.Add(new SZ(m, pIn.Z + hFlight + slopeIn * (m - pIn.S)));
                    o.Add(new SZ(m, pOut.Z + hFlight + slopeOut * (m - pOut.S)));
                    continue;
                }
                o.Add(new SZ(sIn, zIn)); o.Add(new SZ(sIn, top));
                o.Add(new SZ(sOut, top)); o.Add(new SZ(sOut, zOut));
                if (!double.IsNaN(kneeOut)) o.Add(new SZ(kneeOut, zOut));
            }
            return Clean(o);
        }

        private static List<SZ> Clean(List<SZ> o)
        {
            var r = new List<SZ>();
            foreach (SZ q in o)
            {
                int n = r.Count;
                if (n > 0 && q.S < r[n - 1].S) { if (q.S < r[n - 1].S - 1.0) continue; }
                if (n > 1 && Math.Abs(q.S - r[n - 1].S) < 0.5 && Math.Abs(r[n - 2].S - q.S) < 0.5) r[n - 1] = q; // ayni yerde uc nokta
                else r.Add(q);
            }
            for (int i = 1; i < r.Count; i++)
                if (Math.Abs(r[i].S - r[i - 1].S) < 0.5 && Math.Abs(r[i].Z - r[i - 1].Z) < 25.0)
                {
                    r[i - 1] = new SZ(r[i].S, Math.Max(r[i].Z, r[i - 1].Z));
                    r.RemoveAt(i--);
                }
            for (int i = 1; i < r.Count - 1; i++)
            {
                if (r[i + 1].S - r[i - 1].S < 1.0 || r[i].S - r[i - 1].S < 0.5 || r[i + 1].S - r[i].S < 0.5) continue;
                if (Math.Abs(PitchAt(r[i - 1], r[i + 1], r[i].S) - r[i].Z) < 0.5) r.RemoveAt(i--);
            }
            return r;
        }

        /// <summary>Cizginin s noktasindaki kotu; sicrama varsa alt kot. Uclarda ayni egimle uzar.</summary>
        public static double ZAt(List<SZ> l, double s)
        {
            double best = double.NaN;
            for (int i = 0; i < l.Count - 1; i++)
            {
                if (l[i + 1].S - l[i].S < 0.5) continue;
                if (s < l[i].S - 0.01 || s > l[i + 1].S + 0.01) continue;
                double z = PitchAt(l[i], l[i + 1], s);
                if (double.IsNaN(best) || z < best) best = z;
            }
            if (!double.IsNaN(best)) return best;
            bool before = s < l[0].S;
            for (int k = 0; k < l.Count - 1; k++)
            {
                int i = before ? k : l.Count - 2 - k;
                if (l[i + 1].S - l[i].S >= 0.5) return PitchAt(l[i], l[i + 1], s);
            }
            return l[0].Z;
        }

        public static double SlopeAt(List<SZ> l, double s)
        {
            return (ZAt(l, s + 1.0) - ZAt(l, s - 1.0)) / 2.0;
        }

        public static bool HasJump(List<SZ> l, double a, double b)
        {
            for (int i = 0; i < l.Count - 1; i++)
                if (l[i + 1].S - l[i].S < 0.5 && l[i].S > a + 1.0 && l[i].S < b - 1.0) return true;
            return false;
        }

        /// <summary>Cizginin [a,b] araligini 3B noktalara cevirir (kot kirilmalari + plan koseleri).</summary>
        public List<Point3> Polyline(List<SZ> l, double a, double b, double lateral, double dz)
        {
            var sz = new List<SZ>();
            sz.Add(new SZ(a, ZAt(l, a)));
            for (int i = 0; i < l.Count; i++)
            {
                if (l[i].S <= a + 0.5 || l[i].S >= b - 0.5) continue;
                bool nearCorner = false;
                for (int k = 1; k < VS.Count - 1; k++)
                    if (Math.Abs(lateral) > 1.0 && Math.Abs(VS[k] - l[i].S) >= 0.5 && Math.Abs(VS[k] - l[i].S) < Math.Abs(lateral) + 20.0) nearCorner = true;
                if (!nearCorner) sz.Add(l[i]);
            }
            sz.Add(new SZ(b, ZAt(l, b)));
            for (int k = 1; k < VS.Count - 1; k++)
            {
                double c = VS[k];
                if (c <= a + 0.5 || c >= b - 0.5) continue;
                int at = sz.FindIndex(q => q.S > c - 0.5);
                if (Math.Abs(sz[at].S - c) < 0.5) continue;
                sz.Insert(at, new SZ(c, ZAt(l, c)));
            }
            var pts = new List<Point3>();
            foreach (SZ q in sz)
            {
                Point3 p = At(q.S, lateral, q.Z + dz);
                if (pts.Count == 0 || pts[pts.Count - 1].DistanceTo(p) > 1.0) pts.Add(p);
            }
            for (int i = 1; i < pts.Count - 1; i++)
                if (Vector3.Cross((pts[i] - pts[i - 1]).Normalized(), (pts[i + 1] - pts[i]).Normalized()).Length < 1e-3) pts.RemoveAt(i--);
            return pts;
        }
    }

    /// <summary>10 merdiven tipi icin korkuluk hatlarini kurar. lat = kol ekseninden korkuluk eksenine mesafe.</summary>
    internal static class RailPathBuilder
    {
        public static List<RailPath> Build(StairParameters p, StairLayoutPlan plan, int side, double lat, bool topLandingOnly)
        {
            var list = new List<RailPath>();
            RailPath r = New(p, side);
            double halfW = p.StairWidth / 2.0, over = lat - halfW; // over > 0: hat kenarin disinda
            bool topRail = plan.TopLanding != null && p.RailingTopLandingSides != 1;
            if (topLandingOnly)
            {
                if (plan.TopLanding == null) return list;
                LandingSegment t = plan.TopLanding;
                double x = t.EntryCenter.X + t.DirY.X * side * lat, y = t.EntryCenter.Y + t.DirY.Y * side * lat;
                r.AddVertex(x, y);
                AddTopLanding(p, plan, r);
                Finish(p, r, list);
                return list;
            }

            FlightSegment fl1 = null, fl2 = null;
            foreach (FlightSegment f in plan.Flights) { if (f.IsBottomFlight) fl1 = f; if (f.IsTopFlight) fl2 = f; }
            LandingSegment land = plan.Landing;
            double y0 = side * lat;

            if (land == null && plan.Winders.Count == 0)
            {
                Vertex(r, fl1, -p.TreadNosing, y0);
                AddLastFlight(p, plan, r, fl1, -p.TreadNosing, y0, topRail);
                Finish(p, r, list);
                return list;
            }

            if (land != null)
            {
                Vertex(r, fl1, -p.TreadNosing, y0);
                double level = land.Elevation;
                bool outer = side == -land.TurnSign;
                if (land.IsStraightLanding)
                {
                    Vertex(r, fl1, fl1.RunLength, y0);
                    FlightSpan(p, r, fl1, 0, r.Length, -p.TreadNosing);
                    double s0 = r.Length;
                    Vertex(r, fl2, 0, y0);
                    LandSpan(r, s0, r.Length, level, true);
                    AddLastFlight(p, plan, r, fl2, 0, y0, topRail);
                }
                else if (outer)
                {
                    Vertex(r, fl1, fl1.RunLength, y0);
                    FlightSpan(p, r, fl1, 0, r.Length, -p.TreadNosing);
                    double s0 = r.Length;
                    Point3 start2 = fl2.ToWorld(0, y0, 0);
                    if (!land.Is180)
                        r.AddVertex(start2.X, V(fl1, y0).Y);
                    else if (p.RailingLandingBack)
                    {
                        r.AddVertex(land.MaxX + over, V(fl1, y0).Y);
                        r.AddVertex(land.MaxX + over, start2.Y);
                    }
                    else
                    {
                        // Sahanlik arkasi istenmedi: hat iki ayri korkuluga bolunur, biri digerinin yolunu kapatmaz
                        r.AddVertex(land.MaxX, V(fl1, y0).Y);
                        LandSpan(r, s0, r.Length, level, true);
                        Finish(p, r, list);
                        r = New(p, side);
                        r.AddVertex(land.MaxX, start2.Y);
                        s0 = 0;
                    }
                    Vertex(r, fl2, 0, y0);
                    LandSpan(r, s0, r.Length, level, true);
                    AddLastFlight(p, plan, r, fl2, 0, y0, topRail);
                }
                else if (!land.Is180)
                {
                    // Ic kose: iki hattin plan kesisimi
                    double xc = fl2.ToWorld(0, y0, 0).X;
                    double x1 = Math.Min(fl1.RunLength, xc);
                    Vertex(r, fl1, x1, y0);
                    FlightSpan(p, r, fl1, 0, r.Length, -p.TreadNosing);
                    double s0 = r.Length;
                    Vertex(r, fl1, xc, y0);
                    LandSpan(r, s0, r.Length, level, true);
                    AddLastFlight(p, plan, r, fl2, over, y0, topRail);
                }
                else
                {
                    double well = p.StairWidth + Math.Max(0.0, p.FlightGap) - 2.0 * lat; // iki ic korkulugun arasi
                    double reach = fl2.Going + p.TreadNosing + 20.0;
                    if (well < 300.0 && reach < (land.MaxX - land.MinX) * 0.45)
                    {
                        // Dar kova: kupeste sahanliga dogru uzar, karsiya duz gecer, ikinci kolun egimine oturur
                        Vertex(r, fl1, fl1.RunLength, y0);
                        FlightSpan(p, r, fl1, 0, r.Length, -p.TreadNosing);
                        double s0 = r.Length;
                        Vertex(r, fl1, fl1.RunLength + reach, y0);
                        Vertex(r, fl2, -reach, y0);
                        Vertex(r, fl2, 0, y0);
                        LandSpan(r, s0, r.Length, level, false);
                        AddLastFlight(p, plan, r, fl2, 0, y0, topRail);
                    }
                    else
                    {
                        // Genis kova: sahanligin bosluga bakan kenari da korunur
                        double x1 = fl1.RunLength - over;
                        Vertex(r, fl1, Math.Min(x1, fl1.RunLength), y0);
                        FlightSpan(p, r, fl1, 0, r.Length, -p.TreadNosing);
                        double s0 = r.Length;
                        Vertex(r, fl1, x1, y0);
                        Vertex(r, fl2, over, y0);
                        if (over < 0) Vertex(r, fl2, 0, y0);
                        LandSpan(r, s0, r.Length, level, true);
                        AddLastFlight(p, plan, r, fl2, Math.Max(0.0, over), y0, topRail);
                    }
                }
                Finish(p, r, list);
                return list;
            }

            BuildWinder(p, plan, r, fl1, fl2, side, lat, topRail);
            Finish(p, r, list);
            return list;
        }

        private static void BuildWinder(StairParameters p, StairLayoutPlan plan, RailPath r, FlightSegment fl1, FlightSegment fl2, int side, double lat, bool topRail)
        {
            double halfW = p.StairWidth / 2.0, over = lat - halfW, y0 = side * lat;
            bool isLeft = p.LayoutType == StairLayoutType.Turn90Winder3Left || p.LayoutType == StairLayoutType.Turn90Winder4Left;
            int turn = isLeft ? 1 : -1;
            bool outer = side == -turn;
            double boxX = plan.Winders[0].Pivot.X;
            double h = plan.RiserInfo.RiserHeight, G = Math.Max(1.0, plan.RiserInfo.ActualGoing), m = h / G, nos = p.TreadNosing;
            double zFirst = plan.Winders[0].TopZ, zAfter = plan.Winders[plan.Winders.Count - 1].TopZ;

            var pitch = new List<SZ>();
            double xStart = fl1 != null ? -nos : boxX - nos;
            r.AddVertex(xStart, y0);
            if (fl1 != null) pitch.Add(new SZ(0, fl1.Origin.Z + h));
            double sA = boxX - nos - xStart;
            double cornerX = outer ? boxX + p.StairWidth + over : boxX - over;
            double sC = cornerX - xStart;
            // Ikinci kol yerel X'i t olan nokta: sB(t). Kolun ilk basamak kenari doner karenin cikis kenarindadir
            double xAtCorner = outer ? -(p.StairWidth + over) : over;
            double s2 = sC - xAtCorner; // t = 0
            if (outer)
            {
                double zB = zAfter + h, sB = s2 - nos;
                double zc = 0.5 * (zFirst + zB);
                foreach (WinderStep w in plan.Winders)
                {
                    // Basamak burnunun hatti kestigi yer
                    double dx = w.FrontOuter.X - w.Pivot.X, dy = w.FrontOuter.Y - w.Pivot.Y;
                    double ty = Math.Abs(dy) > 1e-6 ? (y0 - w.Pivot.Y) / dy : double.MaxValue;
                    double tx = Math.Abs(dx) > 1e-6 ? (cornerX - w.Pivot.X) / dx : double.MaxValue;
                    if (ty <= 0) ty = double.MaxValue;
                    if (tx <= 0) tx = double.MaxValue;
                    if (ty == double.MaxValue && tx == double.MaxValue) continue;
                    if (ty <= tx)
                    {
                        double s = w.Pivot.X + dx * ty - xStart;
                        if (s > sA + 20.0) zc = Math.Max(zc, zFirst + (w.TopZ - zFirst) * (sC - sA) / (s - sA));
                    }
                    else
                    {
                        double s = sC + Math.Abs(w.Pivot.Y + dy * tx - y0);
                        if (s < sB - 20.0) zc = Math.Max(zc, zB - (zB - w.TopZ) * (sB - sC) / (sB - s));
                    }
                }
                pitch.Add(new SZ(sA, zFirst));
                pitch.Add(new SZ(sC, Math.Min(zc, zB)));
                pitch.Add(new SZ(sB, zB));
            }
            else
            {
                // Ic kose: butun doner basamaklar bu noktada yukselir, kupeste dusey cikar
                pitch.Add(new SZ(sC, zFirst + m * (sC - sA)));
                pitch.Add(new SZ(sC, zAfter + h + m * (sC - (s2 - nos))));
            }
            r.AddVertex(cornerX, y0);

            double top = plan.RiserInfo.TotalRise;
            Vector3 d2 = new Vector3(0, turn, 0);
            double run2 = fl2 != null ? fl2.RunLength : 0.0;
            double sEnd = Math.Max(sC + 60.0, s2 + run2);
            r.AddVertex(cornerX, y0 + d2.Y * (sEnd - sC));
            double sKnee = s2 - nos + ((top - zAfter) / h - 1.0) * G; // son kotun burnu
            SZ last = pitch[pitch.Count - 1];
            if (sKnee > last.S + 1.0) pitch.Add(new SZ(sKnee, top));
            if (sEnd - pitch[pitch.Count - 1].S > 60.0 && !(topRail && sEnd - sKnee < G + 60.0)) pitch.Add(new SZ(sEnd, Math.Min(top, pitch[pitch.Count - 1].Z)));
            r.Spans.Add(new RailSpan { S0 = 0, S1 = sEnd, Pitch = pitch });
            // Dikme yerlesimi icin alt bolgeler Pitch'i paylasmaz; yuzey kotu Winder/Flight aramasindan bulunur
            if (topRail) AddTopLanding(p, plan, r);
        }

        /// <summary>
        /// Merdivensiz hat. edge: doseme kenari; lat: kenardan korkuluk eksenine (disa +). Duz kisimlar sahanlik, egimliler kol gibi islenir.
        /// </summary>
        public static RailPath FromPoints(StairParameters p, List<Point3> edge, int side, double lat)
        {
            RailPath r = New(p, side);
            int n = edge.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 n1 = Outward(edge[Math.Max(0, i - 1)], edge[Math.Max(1, i)], side), n2 = Outward(edge[Math.Min(n - 2, i)], edge[Math.Min(n - 1, i + 1)], side);
                double k = lat / (1.0 + n1.X * n2.X + n1.Y * n2.Y);
                r.AddVertex(edge[i].X + (n1.X + n2.X) * k, edge[i].Y + (n1.Y + n2.Y) * k);
            }
            if (r.V.Count != n) return null; // iceri cekilen hat bir kenari yuttu
            for (int i = 0; i < n - 1; i++)
            {
                if (Vector3.Dot(r.V[i + 1] - r.V[i], edge[i + 1] - edge[i]) <= 0) return null;
                double z0 = edge[i].Z, z1 = edge[i + 1].Z;
                RailSpan last = r.Spans.Count > 0 ? r.Spans[r.Spans.Count - 1] : null;
                if (Math.Abs(z1 - z0) < 0.002 * (r.VS[i + 1] - r.VS[i]) + 0.5)
                {
                    if (last != null && last.IsLanding && Math.Abs(last.Level - z0) < 1.0) last.S1 = r.VS[i + 1];
                    else LandSpan(r, r.VS[i], r.VS[i + 1], z0, true);
                }
                else if (last != null && !last.IsLanding) { last.S1 = r.VS[i + 1]; last.Pitch.Add(new SZ(r.VS[i + 1], z1)); }
                else r.Spans.Add(new RailSpan { S0 = r.VS[i], S1 = r.VS[i + 1], Pitch = new List<SZ> { new SZ(r.VS[i], z0), new SZ(r.VS[i + 1], z1) } });
            }
            var one = new List<RailPath>();
            Finish(p, r, one);
            return one.Count > 0 ? r : null;
        }

        public static Vector3 Outward(Point3 a, Point3 b, int side)
        {
            Vector3 d = new Vector3(b.X - a.X, b.Y - a.Y, 0).Normalized();
            return new Vector3(-d.Y * side, d.X * side, 0);
        }

        private static RailPath New(StairParameters p, int side)
        {
            return new RailPath { SideSign = side, Transition = p.RailingTransitionMode };
        }

        private static Point3 V(FlightSegment f, double y) { return f.ToWorld(0, y, 0); }

        private static void Vertex(RailPath r, FlightSegment f, double x, double y)
        {
            Point3 q = f.ToWorld(x, y, 0);
            r.AddVertex(q.X, q.Y);
        }

        private static void LandSpan(RailPath r, double s0, double s1, double level, bool guard)
        {
            r.Spans.Add(new RailSpan { S0 = s0, S1 = s1, IsLanding = true, Level = level, Guard = guard });
        }

        /// <summary>Kol bolgesi. Burun cizgisi: x = -burun'da ilk basamak kotu, her adimda bir riht.</summary>
        private static RailSpan FlightSpan(StairParameters p, RailPath r, FlightSegment f, double s0, double s1, double xAtS0)
        {
            double m = f.RiserHeight / f.Going;
            double sNose1 = s0 - p.TreadNosing - xAtS0; // ilk burnun S'i
            double sKnee = sNose1 + (f.RiserCount - 1) * f.Going, zKnee = f.Origin.Z + f.RiserCount * f.RiserHeight;
            double sFirst = Math.Max(s0, sNose1);
            var sp = new RailSpan { S0 = s0, S1 = s1, Flight = f, XAtS0 = xAtS0, Pitch = new List<SZ>() };
            double a = Math.Min(sFirst, sKnee - 50.0);
            sp.Pitch.Add(new SZ(a, zKnee - m * (sKnee - a)));
            sp.Pitch.Add(new SZ(sKnee, zKnee));
            r.Spans.Add(sp);
            return sp;
        }

        private static void AddLastFlight(StairParameters p, StairLayoutPlan plan, RailPath r, FlightSegment f, double xNow, double y0, bool topRail)
        {
            double s0 = r.Length;
            Vertex(r, f, f.RunLength, y0);
            RailSpan sp = FlightSpan(p, r, f, s0, r.Length, xNow);
            if (topRail) { AddTopLanding(p, plan, r); return; }
            SZ knee = sp.Pitch[1];
            if (r.Length - knee.S > 60.0) sp.Pitch.Add(new SZ(r.Length, knee.Z)); // ust kottaki son basamak uzerinde duz gider
        }

        private static void AddTopLanding(StairParameters p, StairLayoutPlan plan, RailPath r)
        {
            LandingSegment t = plan.TopLanding;
            Point3 q = r.V[r.V.Count - 1];
            double s0 = r.Length, len = Math.Max(1.0, p.TopLandingLength);
            r.AddVertex(q.X + t.DirX.X * len, q.Y + t.DirX.Y * len);
            // Ayni dogrultudaki ara nokta kose degildir
            int n = r.V.Count;
            if (n >= 3 && Vector3.Cross((r.V[n - 2] - r.V[n - 3]).Normalized(), (r.V[n - 1] - r.V[n - 2]).Normalized()).Length < 1e-3) { r.V.RemoveAt(n - 2); r.VS.RemoveAt(n - 2); }
            LandSpan(r, s0, r.Length, t.Elevation, true);
        }

        private static void Finish(StairParameters p, RailPath r, List<RailPath> list)
        {
            for (int i = 1; i < r.V.Count - 1; i++)
                if (Vector3.Cross((r.V[i] - r.V[i - 1]).Normalized(), (r.V[i + 1] - r.V[i]).Normalized()).Length < 1e-3) { r.V.RemoveAt(i); r.VS.RemoveAt(i); i--; }
            if (r.V.Count < 2 || r.Spans.Count == 0) return;
            r.A = Math.Max(-300.0, Math.Min(p.RailingStartOffset, r.Length * 0.4));
            r.B = r.Length - Math.Max(-300.0, Math.Min(p.RailingEndOffset, r.Length * 0.4));
            list.Add(r);
        }
    }
}
