using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;

namespace StairCore.Engines.Railing
{
    /// <summary>
    /// 10 merdiven tipi + Ara/Ust Sahanlik + Doner Yelpaze icin 3B korkuluk eksen zincirini,
    /// baslangic/bitis ofsetlerini ve kol->sahanlik gecis geometrisini (Egim Kesisimi / Deveboynu / Sabit) uretir.
    /// </summary>
    internal static class RailingPathBuilder
    {
        public static List<RailNode> BuildSidePathChain(
            StairParameters p, StairLayoutPlan plan, int sideSign, double latDist,
            double flightH, double landH, bool topLandingOnly)
        {
            var nodes = new List<RailNode>();
            if (topLandingOnly)
            {
                AppendTopLandingRailNodes(p, plan, sideSign, latDist, landH, nodes);
                ApplyStartEndOffsets(p, nodes);
                return nodes;
            }

            double yOff = sideSign * latDist;
            double nosing = p.TreadNosing;
            double effLandH = (p.RailingTransitionMode == RailingTransitionMode.UniformHeight) ? flightH : landH;

            if (plan.Flights.Count == 1 && plan.Landing == null && plan.Winders.Count == 0)
            {
                FlightSegment fl = plan.Flights[0];
                Vector3 outN = new Vector3(fl.DirY.X * sideSign, fl.DirY.Y * sideSign, 0);
                nodes.Add(new RailNode(fl.ToWorld(-nosing, yOff, fl.RiserHeight), flightH, false, outN, fl.Index));
                AddTopFlightEnd(p, plan, nodes, fl, yOff, flightH, effLandH, outN);
                AppendTopLandingRailNodes(p, plan, sideSign, latDist, effLandH, nodes);
                ApplyStartEndOffsets(p, nodes);
                return nodes;
            }

            // Duz + Ara Sahanlik
            if (plan.Landing != null && plan.Landing.IsStraightLanding && plan.Flights.Count >= 2)
            {
                FlightSegment fl1 = plan.Flights[0];
                FlightSegment fl2 = plan.Flights[1];
                LandingSegment land = plan.Landing;
                Vector3 outN = new Vector3(0, sideSign, 0);

                nodes.Add(new RailNode(fl1.ToWorld(-nosing, yOff, fl1.RiserHeight), flightH, false, outN, fl1.Index));
                AddRailNode(nodes, new RailNode(new Point3(land.MinX, yOff, land.Elevation), effLandH, true, outN, -1));
                AddRailNode(nodes, new RailNode(fl2.ToWorld(PitchLineStart(p, fl2, land.MaxX - land.MinX), yOff, 0), effLandH, true, outN, -1));
                AddTopFlightEnd(p, plan, nodes, fl2, yOff, flightH, effLandH, outN);
                AppendTopLandingRailNodes(p, plan, sideSign, latDist, effLandH, nodes);
                ApplyStartEndOffsets(p, nodes);
                return nodes;
            }

            // 90° Ara Sahanlikli
            if (plan.Landing != null && !plan.Landing.Is180 && plan.Flights.Count >= 2)
            {
                FlightSegment fl1 = plan.Flights[0];
                FlightSegment fl2 = plan.Flights[1];
                LandingSegment land = plan.Landing;
                int turnSign = land.TurnSign;
                Vector3 out1 = new Vector3(fl1.DirY.X * sideSign, fl1.DirY.Y * sideSign, 0);
                Vector3 out2 = new Vector3(fl2.DirY.X * sideSign, fl2.DirY.Y * sideSign, 0);

                nodes.Add(new RailNode(fl1.ToWorld(-nosing, yOff, fl1.RiserHeight), flightH, false, out1, fl1.Index));
                bool isOuter = (sideSign == -turnSign);
                if (isOuter)
                {
                    Point3 fl2Start = fl2.ToWorld(PitchLineStart(p, fl2, p.StairWidth), yOff, 0);
                    AddRailNode(nodes, new RailNode(new Point3(land.MinX, yOff, land.Elevation), effLandH, true, out1, -1));
                    AddRailNode(nodes, new RailNode(new Point3(fl2Start.X, yOff, land.Elevation), effLandH, true, out1, -1));
                    AddRailNode(nodes, new RailNode(fl2Start, effLandH, true, out2, -1));
                }
                else
                {
                    Point3 fl2Start = fl2.ToWorld(0, yOff, 0);
                    AddRailNode(nodes, new RailNode(new Point3(land.MinX, yOff, land.Elevation), effLandH, true, out1, -1));
                    AddRailNode(nodes, new RailNode(new Point3(fl2Start.X, fl2Start.Y, land.Elevation), effLandH, true, out2, -1));
                }
                AddTopFlightEnd(p, plan, nodes, fl2, yOff, flightH, effLandH, out2);
                AppendTopLandingRailNodes(p, plan, sideSign, latDist, effLandH, nodes);
                ApplyStartEndOffsets(p, nodes);
                return nodes;
            }

            // 180° U-Sahanlikli
            if (plan.Landing != null && plan.Landing.Is180 && plan.Flights.Count >= 2)
            {
                FlightSegment fl1 = plan.Flights[0];
                FlightSegment fl2 = plan.Flights[1];
                LandingSegment land = plan.Landing;
                int turnSign = land.TurnSign;
                Vector3 out1 = new Vector3(fl1.DirY.X * sideSign, fl1.DirY.Y * sideSign, 0);
                Vector3 out2 = new Vector3(fl2.DirY.X * sideSign, fl2.DirY.Y * sideSign, 0);

                nodes.Add(new RailNode(fl1.ToWorld(-nosing, yOff, fl1.RiserHeight), flightH, false, out1, fl1.Index));
                bool isOuter = (sideSign == -turnSign);
                Point3 fl2Start = fl2.ToWorld(0, yOff, 0);
                if (isOuter)
                {
                    double xOuter = land.MaxX + (latDist - p.StairWidth / 2.0);
                    AddRailNode(nodes, new RailNode(new Point3(land.MinX, yOff, land.Elevation), effLandH, true, out1, -1));
                    // Sahanlik arkasi istenmediyse hat burada kesilir; tek parca devam etse korkuluk cikis yolunu kapatirdi
                    AddRailNode(nodes, new RailNode(new Point3(xOuter, yOff, land.Elevation), effLandH, true, out1, -1) { BreakAfter = !p.RailingLandingBack });
                    AddRailNode(nodes, new RailNode(new Point3(xOuter, fl2Start.Y, land.Elevation), effLandH, true, out2, -1));
                    fl2Start = fl2.ToWorld(PitchLineStart(p, fl2, xOuter - land.MinX), yOff, 0);
                    AddRailNode(nodes, new RailNode(new Point3(fl2Start.X, fl2Start.Y, land.Elevation), effLandH, true, out2, -1));
                }
                else
                {
                    AddRailNode(nodes, new RailNode(new Point3(land.MinX, yOff, land.Elevation), effLandH, true, out1, -1));
                    AddRailNode(nodes, new RailNode(new Point3(fl2Start.X, fl2Start.Y, land.Elevation), effLandH, true, out2, -1));
                }
                AddTopFlightEnd(p, plan, nodes, fl2, yOff, flightH, effLandH, out2);
                AppendTopLandingRailNodes(p, plan, sideSign, latDist, effLandH, nodes);
                ApplyStartEndOffsets(p, nodes);
                return nodes;
            }

            // 90° Doner Yelpaze (Winder)
            if (plan.Winders.Count > 0)
            {
                bool isLeft = (p.LayoutType == StairLayoutType.Turn90Winder3Left || p.LayoutType == StairLayoutType.Turn90Winder4Left);
                int turnSign = isLeft ? 1 : -1;
                double maxX = double.MinValue;
                foreach (var w in plan.Winders)
                    foreach (var pt in w.Polygon)
                        if (pt.X > maxX) maxX = pt.X;

                FlightSegment fl1 = plan.Flights.Count > 0 && plan.Flights[0].IsBottomFlight ? plan.Flights[0] : null;
                FlightSegment fl2 = plan.Flights.Count > 0 && plan.Flights[plan.Flights.Count - 1].IsTopFlight ? plan.Flights[plan.Flights.Count - 1] : null;
                Vector3 out1 = new Vector3(0, sideSign, 0);
                Vector3 out2 = fl2 != null ? new Vector3(fl2.DirY.X * sideSign, fl2.DirY.Y * sideSign, 0) : new Vector3(-turnSign * sideSign, 0, 0);

                if (fl1 != null)
                {
                    nodes.Add(new RailNode(fl1.ToWorld(-nosing, yOff, fl1.RiserHeight), flightH, false, out1, fl1.Index));
                    AddRailNode(nodes, new RailNode(fl1.ToWorld(fl1.RunLength, yOff, fl1.RiserCount * fl1.RiserHeight), flightH, false, out1, fl1.Index));
                }

                double zMidW = plan.Winders[plan.Winders.Count / 2].TopZ;
                bool isOuter = (sideSign == -turnSign);
                if (isOuter)
                {
                    double xOuter = maxX + (latDist - p.StairWidth / 2.0);
                    AddRailNode(nodes, new RailNode(new Point3(xOuter, yOff, zMidW), flightH, false, out1, -1));
                }

                if (fl2 != null)
                {
                    AddRailNode(nodes, new RailNode(fl2.ToWorld(0, yOff, 0), flightH, false, out2, fl2.Index));
                    AddTopFlightEnd(p, plan, nodes, fl2, yOff, flightH, effLandH, out2);
                }
                AppendTopLandingRailNodes(p, plan, sideSign, latDist, effLandH, nodes);
                ApplyStartEndOffsets(p, nodes);
            }

            return nodes;
        }

        /// <summary>
        /// 2. kolun burun cizgisinin sahanlik kotuna indigi yer (kol yerel X). Ilk basamak bir riht yukarida basladigi icin
        /// korkuluk egimi sahanlik kenarindan degil buradan baslar; aksi halde ilk basamaklarda bir riht alcak kalir.
        /// Sahanlikta yer yoksa (ic kose) 0.
        /// </summary>
        private static double PitchLineStart(StairParameters p, FlightSegment fl, double room)
        {
            double back = fl.Going + p.TreadNosing;
            return room > back + 60.0 ? -back : 0.0;
        }

        /// <summary>Son kolun ust ucu. Doseme hizasinda son basamak varsa egim onun burnunda biter, sonra duz gider.</summary>
        private static void AddTopFlightEnd(
            StairParameters p, StairLayoutPlan plan, List<RailNode> nodes, FlightSegment fl,
            double yOff, double flightH, double landH, Vector3 outN)
        {
            double zEnd = fl.RiserCount * fl.RiserHeight;
            if (fl.TreadCount >= fl.RiserCount && fl.TreadCount >= 2)
            {
                Point3 knee = fl.ToWorld((fl.TreadCount - 1) * fl.Going - p.TreadNosing, yOff, zEnd);
                if (plan.TopLanding != null && p.RailingTopLandingSides != 1)
                {
                    AddRailNode(nodes, new RailNode(knee, landH, true, outN, -1));
                    return; // ust sahanlik hatti ayni kotta devam eder
                }
                AddRailNode(nodes, new RailNode(knee, flightH, false, outN, fl.Index));
            }
            AddRailNode(nodes, new RailNode(fl.ToWorld(fl.RunLength, yOff, zEnd), flightH, false, outN, fl.Index));
        }

        private static void AppendTopLandingRailNodes(
            StairParameters p, StairLayoutPlan plan, int sideSign, double latDist, double landH, List<RailNode> nodes)
        {
            if (plan.TopLanding == null || p.RailingTopLandingSides == 1) return;
            LandingSegment tl = plan.TopLanding;
            double len = Math.Max(1.0, p.TopLandingLength);
            double yOff = sideSign * latDist;
            Vector3 outN = new Vector3(tl.DirY.X * sideSign, tl.DirY.Y * sideSign, 0);

            Point3 pStart = new Point3(
                tl.EntryCenter.X + tl.DirY.X * yOff,
                tl.EntryCenter.Y + tl.DirY.Y * yOff,
                tl.Elevation);
            Point3 pEnd = new Point3(
                pStart.X + tl.DirX.X * len,
                pStart.Y + tl.DirX.Y * len,
                tl.Elevation);

            RailNode prev = nodes.Count > 0 ? nodes[nodes.Count - 1] : null;
            if (prev == null || !prev.IsLanding || Math.Abs(prev.BasePt.Z - tl.Elevation) > 1.0)
                AddRailNode(nodes, new RailNode(pStart, landH, true, outN, -1));
            AddRailNode(nodes, new RailNode(pEnd, landH, true, outN, -1));
        }

        private static void AddRailNode(List<RailNode> list, RailNode node)
        {
            if (list.Count > 0 && list[list.Count - 1].BasePt.DistanceTo(node.BasePt) < 5.0)
            {
                if (node.RailHeight > list[list.Count - 1].RailHeight)
                    list[list.Count - 1].RailHeight = node.RailHeight;
                if (node.IsLanding) list[list.Count - 1].IsLanding = true;
                return;
            }
            list.Add(node);
        }

        /// <summary>
        /// Baslangic ve bitis yatay ofsetlerini uygular (pozitif iceri ceker, 0 yerinde birakir, negatif disari uzatir).
        /// </summary>
        private static void ApplyStartEndOffsets(StairParameters p, List<RailNode> nodes)
        {
            if (nodes.Count < 2) return;

            // Baslangic ofseti
            if (Math.Abs(p.RailingStartOffset) > 0.5)
            {
                RailNode a = nodes[0];
                RailNode b = nodes[1];
                double dx = b.BasePt.X - a.BasePt.X;
                double dy = b.BasePt.Y - a.BasePt.Y;
                double dz = b.BasePt.Z - a.BasePt.Z;
                double hLen = Math.Sqrt(dx * dx + dy * dy);
                if (hLen > 10.0)
                {
                    double off = Math.Min(p.RailingStartOffset, hLen - 20.0);
                    double t = off / hLen;
                    a.BasePt = new Point3(a.BasePt.X + t * dx, a.BasePt.Y + t * dy, a.BasePt.Z + t * dz);
                }
            }

            // Bitis ofseti
            if (Math.Abs(p.RailingEndOffset) > 0.5)
            {
                RailNode a = nodes[nodes.Count - 2];
                RailNode b = nodes[nodes.Count - 1];
                double dx = b.BasePt.X - a.BasePt.X;
                double dy = b.BasePt.Y - a.BasePt.Y;
                double dz = b.BasePt.Z - a.BasePt.Z;
                double hLen = Math.Sqrt(dx * dx + dy * dy);
                if (hLen > 10.0)
                {
                    double off = Math.Min(p.RailingEndOffset, hLen - 20.0);
                    double t = off / hLen;
                    b.BasePt = new Point3(b.BasePt.X - t * dx, b.BasePt.Y - t * dy, b.BasePt.Z - t * dz);
                }
            }
        }

        /// <summary>
        /// Kol->Sahanlik yukseklik gecislerini (SlopeIntersection / VerticalGooseneck / UniformHeight) uygulayarak
        /// temiz 3B ust kupeste merkez cizgisini olusturur.
        /// </summary>
        public static List<Point3> BuildElevatedRailPolyline(
            StairParameters p, List<RailNode> chain, double zOffsetFromTop, double lateralShift)
        {
            var pts = new List<Point3>(chain.Count + 6);
            if (chain.Count < 2) return pts;

            double flightH = p.RailingFlightHeight > 100.0 ? p.RailingFlightHeight : 950.0;
            double landH = (p.RailingTransitionMode == RailingTransitionMode.UniformHeight)
                ? flightH
                : (p.RailingLandingHeight > 100.0 ? p.RailingLandingHeight : 1100.0);

            for (int i = 0; i < chain.Count; i++)
            {
                RailNode cur = chain[i];
                double ox = cur.OutNormal.X * lateralShift;
                double oy = cur.OutNormal.Y * lateralShift;

                // Kol -> Sahanlik gecisi (i > 0, onceki segment egimli, sonraki segment yatay sahanlik)
                bool prevSloped = (i > 0) && Math.Abs(cur.BasePt.Z - chain[i - 1].BasePt.Z) > 5.0;
                bool nextFlat = (i < chain.Count - 1) && cur.IsLanding && chain[i + 1].IsLanding && Math.Abs(chain[i + 1].BasePt.Z - cur.BasePt.Z) < 1.0;
                bool prevFlat = (i > 0) && cur.IsLanding && chain[i - 1].IsLanding && Math.Abs(cur.BasePt.Z - chain[i - 1].BasePt.Z) < 1.0;
                bool nextSloped = (i < chain.Count - 1) && Math.Abs(chain[i + 1].BasePt.Z - cur.BasePt.Z) > 5.0;

                if (prevSloped && nextFlat && Math.Abs(landH - flightH) > 5.0)
                {
                    if (p.RailingTransitionMode == RailingTransitionMode.VerticalGooseneck)
                    {
                        // Deveboynu: egimli hat Hf'de biter, dikey olarak Hl'ye cikar
                        AddDistinctPt(pts, new Point3(cur.BasePt.X + ox, cur.BasePt.Y + oy, cur.BasePt.Z + flightH + zOffsetFromTop));
                        AddDistinctPt(pts, new Point3(cur.BasePt.X + ox, cur.BasePt.Y + oy, cur.BasePt.Z + landH + zOffsetFromTop));
                        continue;
                    }
                    else if (p.RailingTransitionMode == RailingTransitionMode.SlopeIntersection)
                    {
                        // EN ISO 14122-3: egimli kupeste cizgisi yatay Hl kotunu kestigi noktada kirilir
                        RailNode prev = chain[i - 1];
                        RailNode next = chain[i + 1];
                        double dxF = cur.BasePt.X - prev.BasePt.X;
                        double dyF = cur.BasePt.Y - prev.BasePt.Y;
                        double dzF = cur.BasePt.Z - prev.BasePt.Z;
                        double hLenF = Math.Sqrt(dxF * dxF + dyF * dyF);
                        double slope = hLenF > 1e-6 ? dzF / hLenF : 0.0;

                        double dxL = next.BasePt.X - cur.BasePt.X;
                        double dyL = next.BasePt.Y - cur.BasePt.Y;
                        double hLenL = Math.Sqrt(dxL * dxL + dyL * dyL);
                        if (slope > 0.05 && hLenL > 20.0)
                        {
                            double dExt = Math.Min((landH - flightH) / slope, hLenL * 0.45);
                            if (dExt > 5.0)
                            {
                                double ux = dxL / hLenL;
                                double uy = dyL / hLenL;
                                AddDistinctPt(pts, new Point3(cur.BasePt.X + ux * dExt + ox, cur.BasePt.Y + uy * dExt + oy, cur.BasePt.Z + landH + zOffsetFromTop));
                                continue;
                            }
                        }
                    }
                }
                else if (prevFlat && nextSloped && Math.Abs(landH - flightH) > 5.0)
                {
                    if (p.RailingTransitionMode == RailingTransitionMode.VerticalGooseneck)
                    {
                        AddDistinctPt(pts, new Point3(cur.BasePt.X + ox, cur.BasePt.Y + oy, cur.BasePt.Z + landH + zOffsetFromTop));
                        AddDistinctPt(pts, new Point3(cur.BasePt.X + ox, cur.BasePt.Y + oy, cur.BasePt.Z + flightH + zOffsetFromTop));
                        continue;
                    }
                    else if (p.RailingTransitionMode == RailingTransitionMode.SlopeIntersection)
                    {
                        RailNode prev = chain[i - 1];
                        RailNode next = chain[i + 1];
                        double dxF = next.BasePt.X - cur.BasePt.X;
                        double dyF = next.BasePt.Y - cur.BasePt.Y;
                        double dzF = next.BasePt.Z - cur.BasePt.Z;
                        double hLenF = Math.Sqrt(dxF * dxF + dyF * dyF);
                        double slope = hLenF > 1e-6 ? dzF / hLenF : 0.0;

                        double dxL = cur.BasePt.X - prev.BasePt.X;
                        double dyL = cur.BasePt.Y - prev.BasePt.Y;
                        double hLenL = Math.Sqrt(dxL * dxL + dyL * dyL);
                        if (slope > 0.05 && hLenL > 20.0)
                        {
                            double dExt = Math.Min((landH - flightH) / slope, hLenL * 0.45);
                            if (dExt > 5.0)
                            {
                                double ux = dxF / hLenF;
                                double uy = dyF / hLenF;
                                AddDistinctPt(pts, new Point3(cur.BasePt.X + ux * dExt + ox, cur.BasePt.Y + uy * dExt + oy, cur.BasePt.Z + landH + zOffsetFromTop));
                                continue;
                            }
                        }
                    }
                }

                double hUse = cur.IsLanding ? landH : flightH;
                AddDistinctPt(pts, new Point3(cur.BasePt.X + ox, cur.BasePt.Y + oy, cur.BasePt.Z + hUse + zOffsetFromTop));
            }

            return pts;
        }

        private static void AddDistinctPt(List<Point3> list, Point3 pt)
        {
            if (list.Count == 0 || list[list.Count - 1].DistanceTo(pt) >= 2.0)
                list.Add(pt);
        }
    }
}
