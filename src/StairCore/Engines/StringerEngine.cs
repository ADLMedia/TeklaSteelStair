using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines
{
    /// <summary>
    /// Tum sasi tiplerini (Monocoque, Dualcoque, Sac Sasi Duz & Testere Disli)
    /// Duz, 90° Sahanlikli, 90° Doner (3-4), 180° U ve Ust Sahanlikli merdivenler icin uretir.
    /// - Monocoque/Dualcoque sasiler ara sahanlik, doner kose ve ust sahanlik altinda KESINTISIZ 3B zincir olusturur.
    /// - Cranked-Beam tarzi 3B aciortay gonye (CrankedMiter) veya Duz (Butt) birlesim destekler.
    /// - Opsiyonel alt kot kolonlari (Ara sahanlik, Ust sahanlik / bitis veya Her ikisi) uretir.
    /// </summary>
    public static class StringerEngine
    {
        private class RailNode
        {
            public Point3 Point;
            public bool IsFloor; // Z = 0 zemin kesimi
            public RailNode(Point3 p, bool isFloor = false) { Point = p; IsFloor = isFloor; }
        }

        public static void Generate(StairParameters p, StairLayoutPlan plan, StairGeometryResult res)
        {
            double fh = GetEffectiveTreadDepth(p);
            double fhMidLand = GetEffectiveLandingDepth(p, isTop: false);
            double fhTopLand = GetEffectiveLandingDepth(p, isTop: true);

            string strName = string.IsNullOrEmpty(p.StringerName) ? "ŞASİ" : p.StringerName;
            string strPartPre = string.IsNullOrEmpty(p.StringerPartPrefix) ? "PLK" : p.StringerPartPrefix;
            int strPartNo = p.StringerPartStart > 0 ? p.StringerPartStart : 1;
            string strAsmPre = string.IsNullOrEmpty(p.StringerAsmPrefix) ? "MR" : p.StringerAsmPrefix;
            int strAsmNo = p.StringerAsmStart > 0 ? p.StringerAsmStart : 1;

            string pedProfile = string.IsNullOrEmpty(p.PedestalProfile) ? p.TreadFrameProfile : p.PedestalProfile;
            string pedMat = string.IsNullOrEmpty(p.PedestalMaterial) ? p.StringerMaterial : p.PedestalMaterial;
            string pedCls = string.IsNullOrEmpty(p.PedestalClass) ? p.StringerClass : p.PedestalClass;
            string pedName = string.IsNullOrEmpty(p.PedestalName) ? "AYAK" : p.PedestalName;
            string pedPartPre = string.IsNullOrEmpty(p.PedestalPartPrefix) ? "A" : p.PedestalPartPrefix;
            int pedPartNo = p.PedestalPartStart > 0 ? p.PedestalPartStart : 1;

            bool isMainPlaced = false;

            if (p.StringerType == StringerType.Monocoque || p.StringerType == StringerType.Dualcoque)
            {
                double[] yOffsets = p.StringerType == StringerType.Monocoque
                    ? new[] { 0.0 }
                    : new[] { -(p.StairWidth / 2.0 - p.StringerEdgeOffset), (p.StairWidth / 2.0 - p.StringerEdgeOffset) };

                // 1) Kesintisiz 3B sasi zincirleri (Tum kollar + Ara Sahanlik + Doner Kose + Ust Sahanlik)
                int chainNo = 0;
                foreach (double yOff in yOffsets)
                {
                    List<RailNode> chain = BuildContinuousStringerChain(p, plan, yOff, fh, fhMidLand, fhTopLand);
                    EmitStringerChain(p, chain, chainNo++, strName, strPartPre, strPartNo, strAsmPre, strAsmNo, res, ref isMainPlaced);
                }

                // 2) Her duz koldaki basamak destekleri (Profil Ayak veya 45° Pahli Oturma/Bayrak Saci)
                foreach (FlightSegment fl in plan.Flights)
                {
                    if (fl.TreadCount <= 0) continue;
                    double s = fl.RiserHeight / fl.Going;
                    double alpha = Math.Atan(s);
                    double cosA = Math.Cos(alpha);
                    double sinA = Math.Sin(alpha);
                    double zFlat = GetFlatStringerZ(plan, fl, fh, fhMidLand, fhTopLand);

                    foreach (double yOff in yOffsets)
                    {
                        if (p.SupportType == SupportType.SeatGussetPlate)
                        {
                            double seatThk = p.SeatPlateThickness > 0 ? p.SeatPlateThickness : 10.0;
                            double seatChamf = p.SeatPlateChamfer > 0 ? p.SeatPlateChamfer : 0.0;
                            for (int i = 0; i < fl.TreadCount; i++)
                            {
                                AddSeatGussetPlate(
                                    p, fl, i, yOff, fh, s, zFlat,
                                    seatThk, seatChamf,
                                    pedMat, pedCls, pedName, pedPartPre, pedPartNo, strAsmPre, strAsmNo, res);
                            }
                        }
                        else
                        {
                            for (int i = 0; i < fl.TreadCount; i++)
                            {
                                double xm = (i + 0.5) * fl.Going;
                                double zTreadBot = (i + 1) * fl.RiserHeight - fh - p.SupportZGap;
                                double zSpineTop = s * xm - fh;
                                bool onFlat = zFlat < zSpineTop - 0.5; // sase burada sahanlik altinda yatay gidiyor
                                if (onFlat) zSpineTop = zFlat;
                                bool clampFloor = fl.IsBottomFlight && (zSpineTop < fl.FloorZ);
                                double zBot = clampFloor ? fl.FloorZ : zSpineTop;
                                if (zTreadBot - zBot < 2.0) continue;

                                Vector3 slopeVec = new Vector3(fl.DirX.X * cosA, fl.DirX.Y * cosA, sinA);
                                res.Beams.Add(new BeamSpec
                                {
                                    Start = fl.ToWorld(xm, yOff, zBot - 120.0),
                                    End = fl.ToWorld(xm, yOff, zTreadBot + 60.0),
                                    Profile = pedProfile,
                                    Material = pedMat,
                                    Name = pedName,
                                    PartPrefix = pedPartPre,
                                    PartStartNumber = pedPartNo,
                                    AssemblyPrefix = strAsmPre,
                                    AssemblyStartNumber = strAsmNo,
                                    Class = pedCls,
                                    PlanePosition = BeamPlane.Middle,
                                    DepthPosition = BeamDepth.Middle,
                                    Rotation = p.PedestalRotation,
                                    Role = BeamRole.Pedestal,
                                    TreadIndex = fl.FirstGlobalStepIndex + i,
                                    FlightIndex = fl.Index,
                                    FlightDir = fl.DirX,
                                    StartFitting = (clampFloor || onFlat)
                                        ? new PlaneSpec { Origin = fl.ToWorld(xm, yOff, zBot), AxisX = new Vector3(1, 0, 0), AxisY = new Vector3(0, 1, 0) }
                                        : new PlaneSpec { Origin = fl.ToWorld(xm, yOff, zSpineTop), AxisX = slopeVec, AxisY = fl.DirY },
                                    EndFitting = new PlaneSpec
                                    {
                                        Origin = fl.ToWorld(xm, yOff, zTreadBot),
                                        AxisX = new Vector3(1, 0, 0),
                                        AxisY = new Vector3(0, 1, 0)
                                    },
                                    AssemblyGroup = "STRINGER",
                                    IsGroupMainPart = false
                                });
                            }
                        }
                    }
                }
            }
            else
            {
                // SAC SASI (Yan Limon Saci - ContourPlate: Duz veya Testere Disli)
                bool sawtooth = (p.StringerType == StringerType.PlateSawtooth);
                double tPlate = p.PlateThickness > 0 ? p.PlateThickness : 1.0;
                double plateDepth = p.PlateWidth > 0 ? p.PlateWidth : 280.0;
                double topProj = p.PlateTopMargin;
                double waist = p.PlateWaistHeight > 0 ? p.PlateWaistHeight : 80.0;
                StringerBottomConnType botConn = GetEffectiveBottomConn(p);
                bool wantBotBp = WantStringerBasePlate(p, botConn);
                bool wantBotAngle = WantStringerBottomAngle(p, botConn);
                double bpCut = wantBotBp ? p.BasePlateThickness : 0.0;
                int strBpIdx = 0;

                foreach (FlightSegment fl in plan.Flights)
                {
                    if (fl.TreadCount <= 0) continue;
                    double s = fl.RiserHeight / fl.Going;
                    double alpha = Math.Atan(s);
                    double halfTan = Math.Tan(alpha / 2.0);
                    double miterEndAdvance = Math.Max(0.0, (plateDepth - topProj) * halfTan - p.TreadNosing);

                    bool midLandAtEnd = (!fl.IsTopFlight && plan.Landing != null);
                    bool topLandAtEnd = (fl.IsTopFlight && plan.TopLanding != null);
                    double midLandSpan = plan.Landing != null ? (plan.Landing.MaxX - plan.Landing.MinX) : 0.0;
                    double topLandSpan = plan.TopLanding != null ? p.TopLandingLength : 0.0;
                    bool canMiterMid = midLandAtEnd && !sawtooth && (midLandSpan > miterEndAdvance + 20.0);
                    bool canMiterTop = topLandAtEnd && !sawtooth && (topLandSpan > miterEndAdvance + 20.0);

                    bool midLandAtStart = (!fl.IsBottomFlight && plan.Landing != null && plan.Landing.IsStraightLanding);
                    double startRetreat = fl.Going + p.TreadNosing + Math.Abs(topProj) * halfTan;
                    bool canMiterStart = midLandAtStart && !sawtooth && (midLandSpan > miterEndAdvance + startRetreat + 30.0);

                    foreach (double sideSign in new[] { -1.0, 1.0 })
                    {
                        double ySide = sideSign * (p.StairWidth / 2.0 + tPlate / 2.0);
                        bool miterEnd = canMiterTop || (canMiterMid && (plan.Landing.IsStraightLanding || sideSign == -plan.Landing.TurnSign));
                        bool miterStart = canMiterStart;

                        double floorMidX, topEndX, topEndZCenter, topSeatZ;
                        bool emitFloorBp;
                        var pts = BuildSidePlateContour(
                            fl, plan, p, ySide, plateDepth, topProj, waist, sawtooth, fl.FloorZ + bpCut,
                            miterStart, miterEnd, out floorMidX, out emitFloorBp,
                            out topEndX, out topEndZCenter, out topSeatZ);

                        string strTag = "STR_PL_" + fl.Index + "_" + (sideSign < 0 ? "R" : "L");
                        res.Plates.Add(new ContourPlateSpec
                        {
                            Points = pts,
                            Thickness = tPlate,
                            Material = p.StringerMaterial,
                            Name = strName,
                            PartPrefix = strPartPre,
                            PartStartNumber = strPartNo,
                            AssemblyPrefix = strAsmPre,
                            AssemblyStartNumber = strAsmNo,
                            Class = p.StringerClass,
                            DepthPosition = BeamDepth.Middle,
                            AssemblyGroup = "STRINGER",
                            IsGroupMainPart = !isMainPlaced,
                            PartTag = strTag
                        });
                        isMainPlaced = true;

                        if (fl.IsBottomFlight)
                        {
                            double zFloorRef = fl.FloorZ + bpCut + p.PlateStartZOffset;
                            Point3 bpCenter = fl.ToWorld(floorMidX, ySide, zFloorRef);
                            if (wantBotBp && emitFloorBp)
                            {
                                EmitStringerBasePlate(
                                    p, bpCenter.X, bpCenter.Y, zFloorRef, fl.DirX,
                                    strAsmPre, strAsmNo, ++strBpIdx, res);
                            }
                            if (wantBotAngle)
                            {
                                EmitFloorClipAngle(
                                    p, fl, floorMidX, ySide + sideSign * (tPlate / 2.0), zFloorRef,
                                    strAsmPre, strAsmNo, strTag, ++strBpIdx, res);
                            }
                        }

                        if (fl.IsTopFlight && plan.TopLanding == null && p.StringerTopConn != StringerTopConnType.None)
                        {
                            EmitStringerTopConnection(
                                p, fl, ySide, sideSign, tPlate, topEndX, topEndZCenter, topSeatZ,
                                strAsmPre, strAsmNo, strTag, ++strBpIdx, res);
                        }
                    }
                }

                // Sac sasi ara sahanlik ve ust sahanlik kenar saclari (kesintisiz ve ayni genislikte)
                if (plan.Landing != null)
                    AddLandingSidePlates(p, plan, plan.Landing, tPlate, plateDepth, topProj, waist, sawtooth, strName, strPartPre, strPartNo, strAsmPre, strAsmNo, res, ref isMainPlaced);
                if (plan.TopLanding != null)
                    AddTopLandingSidePlates(p, plan, plan.TopLanding, tPlate, plateDepth, topProj, waist, sawtooth, strName, strPartPre, strPartNo, strAsmPre, strAsmNo, res, ref isMainPlaced);

                // Doner basamak dis kenar saci (90° Winder)
                if (plan.Winders.Count > 0)
                    AddWinderPerimeterPlates(p, plan, plan.Winders, tPlate, plateDepth, topProj, waist, sawtooth, strName, strPartPre, strPartNo, strAsmPre, strAsmNo, res, ref isMainPlaced);
            }

            // 3) Opsiyonel Alt Kot Destek Kolonlari (Ara sahanlik, Ust sahanlik / bitis, Her ikisi)
            if (p.ColumnMode != ColumnPlacementMode.None)
                AddSupportColumns(p, plan, fh, fhMidLand, fhTopLand, res);
        }

        /// <summary>
        /// Tek bir Monocoque/Dualcoque sasi hatti (yOff) boyunca baslangic zemininden
        /// tum kollar, ara sahanlik / doner kose ve ust sahanlik dahil KESINTISIZ 3B dugum zincirini olusturur.
        /// </summary>
        private static List<RailNode> BuildContinuousStringerChain(
            StairParameters p, StairLayoutPlan plan, double yOff, double fh, double fhMidLand, double fhTopLand)
        {
            var nodes = new List<RailNode>();
            if (plan.Flights.Count == 0 && plan.Winders.Count == 0) return nodes;

            double h = plan.RiserInfo.RiserHeight;
            double G = plan.RiserInfo.ActualGoing;
            double s = h / G;
            double W = p.StairWidth;

            // --- DURUM 1: DUZ MERDIVEN ---
            if (p.LayoutType == StairLayoutType.Straight)
            {
                FlightSegment fl = plan.Flights[0];
                nodes.Add(FloorNode(fl, yOff, fh, s));
                AppendTopEndOrLanding(nodes, fl, plan.TopLanding, yOff, fh, fhTopLand, s);
                return nodes;
            }

            // --- DURUM 2a: DUZ MERDIVEN + ARA SAHANLIK (tek dogrultuda) ---
            if (plan.Landing != null && plan.Landing.IsStraightLanding)
            {
                FlightSegment fl1 = plan.Flights[0];
                FlightSegment fl2 = plan.Flights[1];
                LandingSegment land = plan.Landing;

                nodes.Add(FloorNode(fl1, yOff, fh, s));

                double zLandStr = Math.Min(land.Elevation - fh, land.Elevation - fhMidLand);
                double x1 = (zLandStr - fl1.Origin.Z + fh) / s;
                double x2 = land.MaxX + (zLandStr - (fl2.Origin.Z - fh)) / s;
                if (x1 >= (fh + fl1.FloorZ) / s + MinSlopedRun && x1 <= x2 - 5.0 && x2 <= land.MaxX + 1.0)
                {
                    AddNodeIfDistinct(nodes, new RailNode(new Point3(x1, yOff, zLandStr)));
                    AddNodeIfDistinct(nodes, new RailNode(new Point3(x2, yOff, zLandStr)));
                }
                else
                {
                    AddNodeIfDistinct(nodes, new RailNode(fl1.ToWorld(fl1.RunLength, yOff, s * fl1.RunLength - fh)));
                    AddNodeIfDistinct(nodes, new RailNode(new Point3(land.MinX, yOff, zLandStr)));
                    AddNodeIfDistinct(nodes, new RailNode(new Point3(land.MaxX, yOff, zLandStr)));
                    AddNodeIfDistinct(nodes, new RailNode(fl2.ToWorld(0.0, yOff, -fh)));
                }
                AppendTopEndOrLanding(nodes, fl2, plan.TopLanding, yOff, fh, fhTopLand, s);
                return nodes;
            }

            // --- DURUM 2: 90° ARA SAHANLIKLI ---
            if (plan.Landing != null && !plan.Landing.Is180)
            {
                FlightSegment fl1 = plan.Flights[0];
                FlightSegment fl2 = plan.Flights[1];
                LandingSegment land = plan.Landing;
                int turnSign = land.TurnSign;

                nodes.Add(FloorNode(fl1, yOff, fh, s));

                // 1. kol hatti ile 2. kol hattinin tam kesisim kosesi (kelepce yok)
                double xCorner = fl2.Origin.X - turnSign * yOff;
                double yExit = turnSign * (W / 2.0);

                // Iki Dualcoque ray icin ortak tek sahanlik alt kotu
                double zLandStr = Math.Min(land.Elevation - fh, land.Elevation - fhMidLand);

                double x1 = (zLandStr - fl1.Origin.Z + fh) / s;
                if (x1 >= (fh + fl1.FloorZ) / s + MinSlopedRun && x1 <= xCorner - 5.0)
                    AddNodeIfDistinct(nodes, new RailNode(new Point3(x1, yOff, zLandStr)));
                else
                    AddNodeIfDistinct(nodes, new RailNode(fl1.ToWorld(fl1.RunLength, yOff, s * fl1.RunLength - fh)));

                AddNodeIfDistinct(nodes, new RailNode(new Point3(xCorner, yOff, zLandStr)));

                double xLocal2 = (zLandStr - (fl2.Origin.Z - fh)) / s; // <= 0
                double distCornerToExit = Math.Abs(yExit - yOff);
                if (xLocal2 <= 0.0 && Math.Abs(xLocal2) < distCornerToExit - 5.0)
                    AddNodeIfDistinct(nodes, new RailNode(fl2.ToWorld(xLocal2, yOff, zLandStr - fl2.Origin.Z)));
                else
                    AddNodeIfDistinct(nodes, new RailNode(fl2.ToWorld(0.0, yOff, -fh)));

                AppendTopEndOrLanding(nodes, fl2, plan.TopLanding, yOff, fh, fhTopLand, s);
                return nodes;
            }

            // --- DURUM 3: 180° U SAHANLIKLI ---
            if (plan.Landing != null && plan.Landing.Is180)
            {
                FlightSegment fl1 = plan.Flights[0];
                FlightSegment fl2 = plan.Flights[1];
                LandingSegment land = plan.Landing;
                int turnSign = land.TurnSign;

                nodes.Add(FloorNode(fl1, yOff, fh, s));

                double y1 = yOff;
                double y2 = fl2.Origin.Y - yOff;
                double landDepth = land.MaxX - land.MinX;

                double xTurn;
                if (Math.Abs(yOff) < 1e-3)
                {
                    xTurn = land.MinX + landDepth * 0.5;
                }
                else
                {
                    bool isOuterRail = (yOff * turnSign) < 0.0;
                    double edgeMargin = Math.Min(Math.Max(p.StringerEdgeOffset, 0.0), landDepth * 0.45);
                    xTurn = isOuterRail
                        ? land.MaxX - edgeMargin
                        : land.MinX + Math.Min(Math.Max(p.StringerEdgeOffset, 120.0), landDepth * 0.45);
                    xTurn = Clamp(xTurn, land.MinX + 10.0, land.MaxX);
                }

                double zLandStr = Math.Min(land.Elevation - fh, land.Elevation - fhMidLand);
                double x1 = (zLandStr - fl1.Origin.Z + fh) / s;
                if (x1 >= (fh + fl1.FloorZ) / s + MinSlopedRun && x1 <= xTurn - 5.0)
                    AddNodeIfDistinct(nodes, new RailNode(new Point3(x1, y1, zLandStr)));
                else
                    AddNodeIfDistinct(nodes, new RailNode(fl1.ToWorld(fl1.RunLength, y1, s * fl1.RunLength - fh)));

                AddNodeIfDistinct(nodes, new RailNode(new Point3(xTurn, y1, zLandStr)));
                AddNodeIfDistinct(nodes, new RailNode(new Point3(xTurn, y2, zLandStr)));

                double xLocal2 = (zLandStr - (fl2.Origin.Z - fh)) / s; // <= 0
                double xKnee2 = land.MinX - xLocal2;
                if (xKnee2 >= land.MinX && xKnee2 <= xTurn - 5.0)
                    AddNodeIfDistinct(nodes, new RailNode(new Point3(xKnee2, y2, zLandStr)));
                else
                    AddNodeIfDistinct(nodes, new RailNode(fl2.ToWorld(0.0, yOff, -fh)));

                AppendTopEndOrLanding(nodes, fl2, plan.TopLanding, yOff, fh, fhTopLand, s);
                return nodes;
            }

            // --- DURUM 4: 90° DONER BASAMAKLI (WINDER) ---
            if (plan.Winders.Count > 0)
            {
                bool isLeft = p.LayoutType == StairLayoutType.Turn90Winder3Left || p.LayoutType == StairLayoutType.Turn90Winder4Left;
                int turnSign = isLeft ? 1 : -1;

                FlightSegment fl1 = null, fl2 = null;
                foreach (var fl in plan.Flights)
                {
                    if (fl.Index == 0) fl1 = fl;
                    else if (fl.Index == 1) fl2 = fl;
                }

                double xBox0 = fl1 != null ? fl1.RunLength : 0.0;
                double z1 = plan.RiserInfo.FirstRiserExtra + (fl1 != null ? s * fl1.RunLength : 0.0) - fh;
                double z2 = (fl2 != null ? fl2.Origin.Z : plan.Winders[plan.Winders.Count - 1].TopZ) - fh;
                double xCorner = xBox0 + W / 2.0 - turnSign * yOff;
                double yCorner = yOff;
                double yExit = turnSign * (W / 2.0);
                double zCorner = 0.5 * (z1 + z2);

                if (fl1 != null && fl1.TreadCount > 0)
                {
                    nodes.Add(FloorNode(fl1, yOff, fh, s));
                    AddNodeIfDistinct(nodes, new RailNode(new Point3(xBox0, yCorner, z1)));
                }
                else
                {
                    nodes.Add(new RailNode(new Point3(xBox0, yCorner, Math.Max(0.0, z1)), isFloor: true));
                }

                // 1. kol hattinin duz devaminda koseye -> 45° 3B dirsekle 2. kol hattina tam hizali baglanti
                AddNodeIfDistinct(nodes, new RailNode(new Point3(xCorner, yCorner, zCorner)));
                AddNodeIfDistinct(nodes, new RailNode(new Point3(xCorner, yExit, z2)));

                if (fl2 != null && fl2.TreadCount > 0)
                {
                    AppendTopEndOrLanding(nodes, fl2, plan.TopLanding, yOff, fh, fhTopLand, s);
                }
                else if (plan.TopLanding != null)
                {
                    double topLen = Math.Max(1.0, p.TopLandingLength);
                    double zTopUnder = Math.Min(plan.TopLanding.Elevation - fh, plan.TopLanding.Elevation - fhTopLand);
                    AddNodeIfDistinct(nodes, new RailNode(new Point3(xCorner, yExit + turnSign * topLen, zTopUnder)));
                }
                return nodes;
            }

            return nodes;
        }

        private const double MinSlopedRun = 50.0;

        /// <summary>Sasenin ust cizgisinin mevcut dosemeyi kestigi nokta.</summary>
        private static RailNode FloorNode(FlightSegment fl, double yOff, double fh, double s)
        {
            return new RailNode(fl.ToWorld((fh + fl.FloorZ) / s, yOff, fl.FloorZ), isFloor: true);
        }

        /// <summary>Ilk riht yukseltilince yan sacin alti dosemeye degmez ya da ucta incecik degerse sac dusey ayakla indirilir.</summary>
        private static bool NeedsFoot(double zBot0, double zFloor, double s)
        {
            return zBot0 + s * 120.0 > zFloor;
        }

        private static void AddPlateFoot(List<Point3> pts, FlightSegment fl, double ySide, double x0, double zFloor, Func<double, double> zBot, out double midX)
        {
            double w = Math.Min(150.0, fl.RunLength * 0.4);
            pts.Add(fl.ToWorld(x0, ySide, zFloor));
            pts.Add(fl.ToWorld(x0 + w, ySide, zFloor));
            pts.Add(fl.ToWorld(x0 + w, ySide, Math.Max(zFloor + 1.0, zBot(x0 + w))));
            midX = x0 + w / 2.0;
        }

        /// <summary>
        /// Kolun sonundaki sahanlik altinda sasenin yatay gittigi ust kot (kol yerel Z). Sahanlik cercevesi basamaktan
        /// derinse yatay kisim kol bitmeden baslar; o bolgedeki ayaklar bu kota inmelidir. Yatay kisim yoksa sonsuz.
        /// </summary>
        private static double GetFlatStringerZ(StairLayoutPlan plan, FlightSegment fl, double fh, double fhMidLand, double fhTopLand)
        {
            LandingSegment land = fl.IsTopFlight ? plan.TopLanding : plan.Landing;
            if (land == null) return double.MaxValue;
            double z = land.Elevation - Math.Max(fh, fl.IsTopFlight ? fhTopLand : fhMidLand) - fl.Origin.Z;
            double s = fl.RiserHeight / fl.Going;
            double xKnee = (z + fh) / s;
            return xKnee < (fl.IsBottomFlight ? (fh + fl.FloorZ) / s : 0.0) + MinSlopedRun ? double.MaxValue : z;
        }

        private static void AppendTopEndOrLanding(
            List<RailNode> nodes, FlightSegment topFl, LandingSegment topLand,
            double yOff, double fh, double fhTopLand, double s)
        {
            if (topLand == null)
            {
                Point3 pEnd = topFl.ToWorld(topFl.RunLength, yOff, s * topFl.RunLength - fh);
                AddNodeIfDistinct(nodes, new RailNode(pEnd));
                return;
            }

            double topLen = Math.Max(1.0,
                Math.Abs(topFl.DirX.X) > 0.5 ? (topLand.MaxX - topLand.MinX) : (topLand.MaxY - topLand.MinY));
            double zTopUnder = Math.Min(topLand.Elevation - fh, topLand.Elevation - fhTopLand);
            // topFl'in egimli hatti: Z(x) = topFl.Origin.Z + s * x - fh
            double xKnee = (zTopUnder - topFl.Origin.Z + fh) / s;
            if (xKnee > topFl.RunLength + topLen - 10.0)
            {
                xKnee = topFl.RunLength + topLen - 10.0;
                zTopUnder = topFl.Origin.Z + s * xKnee - fh;
            }
            else if (xKnee < (topFl.IsBottomFlight ? (fh + topFl.FloorZ) / s : 0.0) + MinSlopedRun)
            {
                xKnee = topFl.RunLength;
                zTopUnder = Math.Min(zTopUnder, topFl.Origin.Z + s * topFl.RunLength - fh);
            }

            AddNodeIfDistinct(nodes, new RailNode(topFl.ToWorld(xKnee, yOff, zTopUnder - topFl.Origin.Z)));
            AddNodeIfDistinct(nodes, new RailNode(topFl.ToWorld(topFl.RunLength + topLen, yOff, zTopUnder - topFl.Origin.Z)));
        }

        private static void AddNodeIfDistinct(List<RailNode> nodes, RailNode next)
        {
            if (nodes.Count == 0 || nodes[nodes.Count - 1].Point.DistanceTo(next.Point) > 5.0)
                nodes.Add(next);
        }

        /// <summary>
        /// 3B dugum zincirindeki her segmenti Tekla BeamSpec'e donusturur ve ic birlesimlere
        /// Cranked-Beam tarzi 3B aciortay Fitting (veya Duz Butt Fitting) atar.
        /// </summary>
        private static void EmitStringerChain(
            StairParameters p, List<RailNode> nodes, int chainNo,
            string strName, string strPartPre, int strPartNo, string strAsmPre, int strAsmNo,
            StairGeometryResult res, ref bool isMainPlaced)
        {
            if (nodes == null || nodes.Count < 2) return;
            bool cranked = (p.StringerJointType == StringerJointType.CrankedMiter);
            int segCount = nodes.Count - 1;
            int idx = chainNo * 1000; // Sol/sag sase plaka ve kosebentleri ayri etiket alir (civata dogru parcaya gider)
            double ext = 380.0; // Tam kesit derinliginin gonye duzleminde temiz kesilmesi icin uzatma

            // Her ic dugum k = 1..segCount-1 icin ortak Fitting duzlemini hesapla
            var jointPlanes = new PlaneSpec[nodes.Count];
            for (int k = 1; k < nodes.Count - 1; k++)
            {
                Point3 prev = nodes[k - 1].Point;
                Point3 curr = nodes[k].Point;
                Point3 next = nodes[k + 1].Point;
                Vector3 u1 = (prev - curr).Normalized();
                Vector3 u2 = (next - curr).Normalized();

                if (cranked)
                {
                    jointPlanes[k] = Build3DCrankedMiterPlane(curr, u1, u2);
                }
                else
                {
                    // Duz (Butt): gelen segmente dik dusey duzlem
                    Vector3 horiz = new Vector3(-u1.X, -u1.Y, 0);
                    if (horiz.Length < 1e-6) horiz = new Vector3(1, 0, 0);
                    Vector3 side = new Vector3(-horiz.Y, horiz.X, 0).Normalized();
                    jointPlanes[k] = new PlaneSpec { Origin = curr, AxisX = side, AxisY = new Vector3(0, 0, 1) };
                }
            }

            for (int i = 0; i < segCount; i++)
            {
                Point3 a = nodes[i].Point;
                Point3 b = nodes[i + 1].Point;
                Vector3 dir = (b - a).Normalized();
                if (dir.Length < 1e-6) continue;

                Point3 pStart = a + dir * (-ext);
                Point3 pEnd = b + dir * ext;

                Vector3 horizDir = new Vector3(dir.X, dir.Y, 0);
                if (horizDir.Length < 1e-6) horizDir = new Vector3(1, 0, 0);
                Vector3 horizNorm = horizDir.Normalized();

                PlaneSpec startFit;
                StringerBottomConnType botConn = GetEffectiveBottomConn(p);
                bool wantBotBp = WantStringerBasePlate(p, botConn);
                bool wantBotAngle = WantStringerBottomAngle(p, botConn);
                string beamTag = "STR_BM_" + chainNo + "_" + i;
                if (i == 0)
                {
                    if (nodes[0].IsFloor)
                    {
                        double zCut = wantBotBp ? p.BasePlateThickness : a.Z;
                        startFit = new PlaneSpec { Origin = new Point3(a.X, a.Y, zCut), AxisX = new Vector3(1, 0, 0), AxisY = new Vector3(0, 1, 0) };
                        double strH, strW;
                        ProfileDimensionParser.Parse(p.StringerProfile, out strH, out strW);
                        double sinA = Math.Max(0.2, Math.Abs(dir.Z));
                        double cx = a.X + 0.5 * (strH / sinA) * horizNorm.X;
                        double cy = a.Y + 0.5 * (strH / sinA) * horizNorm.Y;
                        if (wantBotBp)
                        {
                            EmitStringerBasePlate(p, cx, cy, zCut, horizNorm, strAsmPre, strAsmNo, idx + 1, res);
                        }
                        if (wantBotAngle)
                        {
                            EmitBeamClipAngle(p, cx, cy + strW / 2.0, zCut, horizNorm, false, strAsmPre, strAsmNo, beamTag, idx + 101, res);
                        }
                    }
                    else
                    {
                        startFit = BuildVerticalEndPlane(a, dir);
                    }
                }
                else
                {
                    startFit = jointPlanes[i];
                }

                PlaneSpec endFit = (i == segCount - 1)
                    ? BuildVerticalEndPlane(b, dir)
                    : jointPlanes[i + 1];

                if (i == segCount - 1 && p.StringerTopConn != StringerTopConnType.None)
                {
                    double strH, strW;
                    ProfileDimensionParser.Parse(p.StringerProfile, out strH, out strW);
                    if (p.StringerTopConn == StringerTopConnType.EndPlate)
                    {
                        EmitVerticalEndPlate(p, b.X, b.Y, b.Z - strH / 2.0, horizNorm, strAsmPre, strAsmNo, idx + 201, res);
                    }
                    else if (p.StringerTopConn == StringerTopConnType.ClipAngle)
                    {
                        EmitBeamClipAngle(p, b.X, b.Y, b.Z - strH / 2.0, horizNorm, true, strAsmPre, strAsmNo, beamTag, idx + 301, res);
                    }
                    else if (p.StringerTopConn == StringerTopConnType.BearingPlate)
                    {
                        EmitStringerBasePlate(p, b.X - horizNorm.X * (p.BasePlateLength * 0.4), b.Y - horizNorm.Y * (p.BasePlateLength * 0.4), b.Z - strH, horizNorm, strAsmPre, strAsmNo, idx + 401, res);
                    }
                }

                res.Beams.Add(new BeamSpec
                {
                    Start = pStart,
                    End = pEnd,
                    Profile = p.StringerProfile,
                    Material = p.StringerMaterial,
                    Name = strName,
                    PartPrefix = strPartPre,
                    PartStartNumber = strPartNo,
                    AssemblyPrefix = strAsmPre,
                    AssemblyStartNumber = strAsmNo,
                    Class = p.StringerClass,
                    PlanePosition = BeamPlane.Middle,
                    DepthPosition = BeamDepth.Behind,
                    Rotation = p.StringerRotation,
                    Role = BeamRole.Stringer,
                    FlightIndex = i,
                    FlightDir = horizNorm,
                    StartFitting = startFit,
                    EndFitting = endFit,
                    AssemblyGroup = "STRINGER",
                    IsGroupMainPart = !isMainPlaced,
                    PartTag = beamTag
                });
                isMainPlaced = true;
            }
        }

        /// <summary>
        /// Iki 3B kirisin ortak dugum noktasi K'da Cranked-Beam aciortay Fitting duzlemini uretir.
        /// Dusey egim kirilimlari (XZ/YZ), yatay 90° koseler (XY) ve 3B doner merdiven dirsekleri icin tam gecerlidir.
        /// </summary>
        private static PlaneSpec Build3DCrankedMiterPlane(Point3 K, Vector3 u1, Vector3 u2)
        {
            Vector3 bisector = u1 + u2;
            Vector3 perp = Vector3.Cross(u1, u2);
            if (perp.Length < 1e-5 || bisector.Length < 1e-5)
            {
                // Koliner (180° duz) birlesim -> dik kesim
                return BuildVerticalEndPlane(K, u2);
            }
            return new PlaneSpec
            {
                Origin = K,
                AxisX = bisector.Normalized(),
                AxisY = perp.Normalized()
            };
        }

        private static PlaneSpec BuildVerticalEndPlane(Point3 origin, Vector3 beamDir)
        {
            Vector3 h = new Vector3(beamDir.X, beamDir.Y, 0);
            if (h.Length < 1e-6)
                return new PlaneSpec { Origin = origin, AxisX = new Vector3(1, 0, 0), AxisY = new Vector3(0, 1, 0) };
            Vector3 side = new Vector3(-h.Y, h.X, 0).Normalized();
            return new PlaneSpec { Origin = origin, AxisX = side, AxisY = new Vector3(0, 0, 1) };
        }

        /// <summary>
        /// Merdiven alt kotuna (Z = ColumnBaseOffset, varsayilan 0) kadar inen destek kolonlarini uretir.
        /// </summary>
        private static void AddSupportColumns(
            StairParameters p, StairLayoutPlan plan, double fh, double fhMidLand, double fhTopLand, StairGeometryResult res)
        {
            string colProf = string.IsNullOrEmpty(p.ColumnProfile) ? "P100*100*4" : p.ColumnProfile;
            string colMat = string.IsNullOrEmpty(p.ColumnMaterial) ? p.StringerMaterial : p.ColumnMaterial;
            string colCls = string.IsNullOrEmpty(p.ColumnClass) ? "4" : p.ColumnClass;
            string colName = string.IsNullOrEmpty(p.ColumnName) ? "KOLON" : p.ColumnName;
            string colPre = string.IsNullOrEmpty(p.ColumnPartPrefix) ? "KL" : p.ColumnPartPrefix;
            int colNo = p.ColumnPartStart > 0 ? p.ColumnPartStart : 1;
            string colAsmPre = string.IsNullOrEmpty(p.ColumnAsmPrefix) ? "KLN" : p.ColumnAsmPrefix;
            int colAsmNo = p.ColumnAsmStart > 0 ? p.ColumnAsmStart : 1;

            double ch, cw;
            ProfileDimensionParser.Parse(colProf, out ch, out cw);
            double halfCol = Math.Max(ch, cw) / 2.0;
            bool hasBp = WantColumnBasePlate(p);
            double bpThk = hasBp ? GetColumnBasePlateThickness(p) : 0.0;
            double zBase = p.ColumnBaseOffset;
            int colIdx = 0;

            bool wantMid = (p.ColumnMode == ColumnPlacementMode.MidLanding || p.ColumnMode == ColumnPlacementMode.Both);
            bool wantTop = (p.ColumnMode == ColumnPlacementMode.TopEnd || p.ColumnMode == ColumnPlacementMode.Both);

            if (wantMid)
            {
                if (plan.Landing != null)
                {
                    LandingSegment land = plan.Landing;
                    double zTop = land.Elevation - fhMidLand;
                    double xCol = Math.Max(land.MinX + halfCol, land.MaxX - halfCol);
                    double yMinC = land.MinY + halfCol;
                    double yMaxC = land.MaxY - halfCol;
                    EmitColumn(p, xCol, yMinC, zBase, zTop, bpThk, hasBp, colProf, colMat, colCls, colName, colPre, colNo, colAsmPre, colAsmNo, p.ColumnRotation, ++colIdx, res);
                    if (Math.Abs(yMaxC - yMinC) > halfCol * 1.5)
                        EmitColumn(p, xCol, yMaxC, zBase, zTop, bpThk, hasBp, colProf, colMat, colCls, colName, colPre, colNo, colAsmPre, colAsmNo, p.ColumnRotation, ++colIdx, res);
                }
                else if (plan.Winders.Count > 0)
                {
                    // Doner basamak dis kosesine destek kolonu
                    double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;
                    foreach (var w in plan.Winders)
                        foreach (var pt in w.Polygon)
                        {
                            if (pt.X < minX) minX = pt.X;
                            if (pt.X > maxX) maxX = pt.X;
                            if (pt.Y < minY) minY = pt.Y;
                            if (pt.Y > maxY) maxY = pt.Y;
                        }
                    bool isLeft = p.LayoutType == StairLayoutType.Turn90Winder3Left || p.LayoutType == StairLayoutType.Turn90Winder4Left;
                    double xCol = maxX - halfCol;
                    double yCol = isLeft ? (minY + halfCol) : (maxY - halfCol);
                    double zTop = plan.Winders[plan.Winders.Count / 2].TopZ - fh;
                    EmitColumn(p, xCol, yCol, zBase, zTop, bpThk, hasBp, colProf, colMat, colCls, colName, colPre, colNo, colAsmPre, colAsmNo, p.ColumnRotation, ++colIdx, res);
                }
            }

            if (wantTop)
            {
                if (plan.TopLanding != null)
                {
                    LandingSegment tl = plan.TopLanding;
                    double zTop = tl.Elevation - fhTopLand;
                    // Ust sahanligin cikis (uzak) iki kosesine 2 kolon
                    double lenX = tl.MaxX - tl.MinX;
                    double lenY = tl.MaxY - tl.MinY;
                    Point3 pA, pB;
                    if (Math.Abs(tl.DirX.X) > 0.5)
                    {
                        double xFar = tl.DirX.X > 0 ? (tl.MaxX - halfCol) : (tl.MinX + halfCol);
                        if (lenX < halfCol * 2) xFar = 0.5 * (tl.MinX + tl.MaxX);
                        pA = new Point3(xFar, tl.MinY + halfCol, zTop);
                        pB = new Point3(xFar, tl.MaxY - halfCol, zTop);
                    }
                    else
                    {
                        double yFar = tl.DirX.Y > 0 ? (tl.MaxY - halfCol) : (tl.MinY + halfCol);
                        if (lenY < halfCol * 2) yFar = 0.5 * (tl.MinY + tl.MaxY);
                        pA = new Point3(tl.MinX + halfCol, yFar, zTop);
                        pB = new Point3(tl.MaxX - halfCol, yFar, zTop);
                    }
                    EmitColumn(p, pA.X, pA.Y, zBase, zTop, bpThk, hasBp, colProf, colMat, colCls, colName, colPre, colNo, colAsmPre, colAsmNo, p.ColumnRotation, ++colIdx, res);
                    if (pA.DistanceTo(pB) > halfCol * 1.5)
                        EmitColumn(p, pB.X, pB.Y, zBase, zTop, bpThk, hasBp, colProf, colMat, colCls, colName, colPre, colNo, colAsmPre, colAsmNo, p.ColumnRotation, ++colIdx, res);
                }
                else if (plan.Flights.Count > 0)
                {
                    FlightSegment topFl = plan.Flights[plan.Flights.Count - 1];
                    double zTop = topFl.Origin.Z + topFl.TreadCount * topFl.RiserHeight - fh;
                    double yOffCol = Math.Max(0.0, topFl.Width / 2.0 - halfCol);
                    Point3 pA = topFl.ToWorld(Math.Max(0.0, topFl.RunLength - halfCol), -yOffCol, 0);
                    Point3 pB = topFl.ToWorld(Math.Max(0.0, topFl.RunLength - halfCol), +yOffCol, 0);
                    EmitColumn(p, pA.X, pA.Y, zBase, zTop, bpThk, hasBp, colProf, colMat, colCls, colName, colPre, colNo, colAsmPre, colAsmNo, p.ColumnRotation, ++colIdx, res);
                    if (pA.DistanceTo(pB) > halfCol * 1.5)
                        EmitColumn(p, pB.X, pB.Y, zBase, zTop, bpThk, hasBp, colProf, colMat, colCls, colName, colPre, colNo, colAsmPre, colAsmNo, p.ColumnRotation, ++colIdx, res);
                }
            }
        }

        private static void EmitColumn(
            StairParameters p, double x, double y, double zBase, double zTop, double bpThk, bool hasBp,
            string prof, string mat, string cls, string name,
            string partPre, int partNo, string asmPre, int asmNo, ProfileRotation rot,
            int colIdx, StairGeometryResult res)
        {
            double zColStart = zBase + bpThk;
            if (zTop - zColStart < 20.0) return;
            string group = "COLUMN_" + colIdx;
            string colParent; bool colSub, colSite;
            FramedTreadGenerator.ResolveParentLink(p.TreadAssemblyMode, out colParent, out colSub, out colSite);
            res.Beams.Add(new BeamSpec
            {
                Start = new Point3(x, y, zColStart - 50.0),
                End = new Point3(x, y, zTop + 50.0),
                Profile = prof,
                Material = mat,
                Name = name,
                PartPrefix = partPre,
                PartStartNumber = partNo,
                AssemblyPrefix = asmPre,
                AssemblyStartNumber = asmNo,
                Class = cls,
                PlanePosition = BeamPlane.Middle,
                DepthPosition = BeamDepth.Middle,
                Rotation = rot,
                Role = BeamRole.Generic,
                StartFitting = new PlaneSpec { Origin = new Point3(x, y, zColStart), AxisX = new Vector3(1, 0, 0), AxisY = new Vector3(0, 1, 0) },
                EndFitting = new PlaneSpec { Origin = new Point3(x, y, zTop), AxisX = new Vector3(1, 0, 0), AxisY = new Vector3(0, 1, 0) },
                AssemblyGroup = group,
                IsGroupMainPart = true,
                ParentAssemblyGroup = colParent,
                ConnectAsSubAssembly = colSub,
                ConnectAsSiteWeld = colSite
            });
            if (hasBp)
            {
                bool legacyFallback = !p.ColumnBasePlateEnabled && p.BasePlateEnabled;
                double bpW = legacyFallback ? p.BasePlateWidth : p.ColumnBasePlateWidth;
                double bpL = legacyFallback ? p.BasePlateLength : p.ColumnBasePlateLength;
                string bpMat = legacyFallback ? mat : (string.IsNullOrEmpty(p.ColumnBasePlateMaterial) ? mat : p.ColumnBasePlateMaterial);
                string bpCls = legacyFallback ? cls : (string.IsNullOrEmpty(p.ColumnBasePlateClass) ? cls : p.ColumnBasePlateClass);
                string bpName = legacyFallback ? "BASE_PLATE" : (string.IsNullOrEmpty(p.ColumnBasePlateName) ? "KOLON_TP" : p.ColumnBasePlateName);
                string bpPre = legacyFallback ? "BP" : (string.IsNullOrEmpty(p.ColumnBasePlatePartPrefix) ? "KTP" : p.ColumnBasePlatePartPrefix);
                int bpNo = legacyFallback ? 1 : (p.ColumnBasePlatePartStart > 0 ? p.ColumnBasePlatePartStart : 1);
                string tag = "BP_COL_" + colIdx;

                EmitHorizontalBasePlate(
                    x, y, zColStart, bpL, bpW, bpThk,
                    bpMat, bpCls, bpName, bpPre, bpNo, asmPre, asmNo, group, tag, res);

                if (p.BoltMode != BoltCreationMode.None)
                {
                    EmitPlateBolts(
                        p, new Point3(x, y, zColStart), new Point3(x + 100.0, y, zColStart),
                        ProfileRotation.Top, p.ColumnBoltDistX, p.ColumnBoltDistY, p.ColumnBoltDeleteList,
                        tag, tag, bpThk + 40.0, res);
                }
            }
        }

        private static StringerBottomConnType GetEffectiveBottomConn(StairParameters p)
        {
            if (p.StringerBottomConn != StringerBottomConnType.None) return p.StringerBottomConn;
            return p.BasePlateEnabled ? StringerBottomConnType.BasePlate : StringerBottomConnType.None;
        }

        private static bool WantStringerBasePlate(StairParameters p, StringerBottomConnType conn)
        {
            return (conn == StringerBottomConnType.BasePlate || conn == StringerBottomConnType.BasePlateAndAngle)
                && p.BasePlateThickness > 0.0 && p.BasePlateWidth > 0.0 && p.BasePlateLength > 0.0;
        }

        private static bool WantStringerBottomAngle(StairParameters p, StringerBottomConnType conn)
        {
            return (conn == StringerBottomConnType.ClipAngle || conn == StringerBottomConnType.BasePlateAndAngle)
                && !string.IsNullOrEmpty(p.ClipAngleProfile) && p.ClipAngleLength > 0.0;
        }

        private static bool WantColumnBasePlate(StairParameters p)
        {
            if (p.ColumnBasePlateEnabled)
                return p.ColumnBasePlateThickness > 0.0 && p.ColumnBasePlateWidth > 0.0 && p.ColumnBasePlateLength > 0.0;
            return p.BasePlateEnabled && p.StringerBottomConn == StringerBottomConnType.None
                && p.BasePlateThickness > 0.0 && p.BasePlateWidth > 0.0 && p.BasePlateLength > 0.0;
        }

        private static double GetColumnBasePlateThickness(StairParameters p)
        {
            if (p.ColumnBasePlateEnabled) return p.ColumnBasePlateThickness;
            return p.BasePlateThickness;
        }

        private static void EmitHorizontalBasePlate(
            double cx, double cy, double zTop, double bpL, double bpW, double bpThk,
            string mat, string cls, string name, string partPre, int partNo,
            string asmPre, int asmNo, string asmGroup, string partTag, StairGeometryResult res)
        {
            double hl = bpL / 2.0;
            double hw = bpW / 2.0;
            res.Plates.Add(new ContourPlateSpec
            {
                Points = new List<Point3>
                {
                    new Point3(cx - hl, cy - hw, zTop),
                    new Point3(cx + hl, cy - hw, zTop),
                    new Point3(cx + hl, cy + hw, zTop),
                    new Point3(cx - hl, cy + hw, zTop)
                },
                Thickness = bpThk,
                Material = mat,
                Name = name,
                PartPrefix = partPre,
                PartStartNumber = partNo,
                AssemblyPrefix = asmPre,
                AssemblyStartNumber = asmNo,
                Class = cls,
                DepthPosition = BeamDepth.Behind,
                AssemblyGroup = asmGroup,
                IsGroupMainPart = false,
                PartTag = partTag
            });
        }

        private static void EmitStringerBasePlate(
            StairParameters p, double cx, double cy, double zTop, Vector3 dirX,
            string asmPre, int asmNo, int idx, StairGeometryResult res)
        {
            bool legacyName = p.BasePlateEnabled && p.StringerBottomConn == StringerBottomConnType.None && p.BasePlateName == "TABAN_PL";
            string mat = string.IsNullOrEmpty(p.BasePlateMaterial) ? p.StringerMaterial : p.BasePlateMaterial;
            string cls = string.IsNullOrEmpty(p.BasePlateClass) ? p.StringerClass : p.BasePlateClass;
            string name = legacyName ? "BASE_PLATE" : (string.IsNullOrEmpty(p.BasePlateName) ? "TABAN_PL" : p.BasePlateName);
            string pre = string.IsNullOrEmpty(p.BasePlatePartPrefix) ? "TP" : p.BasePlatePartPrefix;
            int no = p.BasePlatePartStart > 0 ? p.BasePlatePartStart : 1;
            string tag = "BP_STR_" + idx;

            Vector3 ux = (dirX.Length > 1e-6) ? new Vector3(dirX.X, dirX.Y, 0).Normalized() : new Vector3(1, 0, 0);
            Vector3 uy = new Vector3(-ux.Y, ux.X, 0);
            double hl = p.BasePlateLength / 2.0;
            double hw = p.BasePlateWidth / 2.0;

            res.Plates.Add(new ContourPlateSpec
            {
                Points = new List<Point3>
                {
                    new Point3(cx - ux.X * hl - uy.X * hw, cy - ux.Y * hl - uy.Y * hw, zTop),
                    new Point3(cx + ux.X * hl - uy.X * hw, cy + ux.Y * hl - uy.Y * hw, zTop),
                    new Point3(cx + ux.X * hl + uy.X * hw, cy + ux.Y * hl + uy.Y * hw, zTop),
                    new Point3(cx - ux.X * hl + uy.X * hw, cy - ux.Y * hl + uy.Y * hw, zTop)
                },
                Thickness = p.BasePlateThickness,
                Material = mat,
                Name = name,
                PartPrefix = pre,
                PartStartNumber = no,
                AssemblyPrefix = asmPre,
                AssemblyStartNumber = asmNo,
                Class = cls,
                DepthPosition = BeamDepth.Behind,
                AssemblyGroup = "STRINGER",
                IsGroupMainPart = false,
                PartTag = tag
            });

            if (p.BoltMode != BoltCreationMode.None)
            {
                EmitPlateBolts(
                    p,
                    new Point3(cx, cy, zTop),
                    new Point3(cx + ux.X * 100.0, cy + ux.Y * 100.0, zTop),
                    ProfileRotation.Top, p.BoltDistX, p.BoltDistY, p.BoltDeleteList,
                    tag, tag, p.BasePlateThickness + 40.0, res);
            }
        }

        private static void EmitVerticalEndPlate(
            StairParameters p, double cx, double cy, double cz, Vector3 dirX,
            string asmPre, int asmNo, int idx, StairGeometryResult res)
        {
            if (p.BasePlateThickness <= 0 || p.BasePlateWidth <= 0 || p.BasePlateLength <= 0) return;
            string mat = string.IsNullOrEmpty(p.BasePlateMaterial) ? p.StringerMaterial : p.BasePlateMaterial;
            string cls = string.IsNullOrEmpty(p.BasePlateClass) ? p.StringerClass : p.BasePlateClass;
            string name = string.IsNullOrEmpty(p.BasePlateName) ? "ALIN_PL" : p.BasePlateName;
            string pre = string.IsNullOrEmpty(p.BasePlatePartPrefix) ? "TP" : p.BasePlatePartPrefix;
            int no = p.BasePlatePartStart > 0 ? p.BasePlatePartStart : 1;
            string tag = "EP_STR_" + idx;

            Vector3 ux = (dirX.Length > 1e-6) ? new Vector3(dirX.X, dirX.Y, 0).Normalized() : new Vector3(1, 0, 0);
            Vector3 uy = new Vector3(-ux.Y, ux.X, 0);
            double hw = p.BasePlateWidth / 2.0;
            double hh = p.BasePlateLength / 2.0;
            double px = cx + ux.X * (p.BasePlateThickness / 2.0);
            double py = cy + ux.Y * (p.BasePlateThickness / 2.0);

            res.Plates.Add(new ContourPlateSpec
            {
                Points = new List<Point3>
                {
                    new Point3(px - uy.X * hw, py - uy.Y * hw, cz - hh),
                    new Point3(px + uy.X * hw, py + uy.Y * hw, cz - hh),
                    new Point3(px + uy.X * hw, py + uy.Y * hw, cz + hh),
                    new Point3(px - uy.X * hw, py - uy.Y * hw, cz + hh)
                },
                Thickness = p.BasePlateThickness,
                Material = mat,
                Name = name,
                PartPrefix = pre,
                PartStartNumber = no,
                AssemblyPrefix = asmPre,
                AssemblyStartNumber = asmNo,
                Class = cls,
                DepthPosition = BeamDepth.Middle,
                AssemblyGroup = "STRINGER",
                IsGroupMainPart = false,
                PartTag = tag
            });

            if (p.BoltMode != BoltCreationMode.None)
            {
                EmitPlateBolts(
                    p,
                    new Point3(px, py, cz),
                    new Point3(px + uy.X * 100.0, py + uy.Y * 100.0, cz),
                    ProfileRotation.Front, p.BoltDistX, p.BoltDistY, p.BoltDeleteList,
                    tag, tag, p.BasePlateThickness + 40.0, res);
            }
        }

        private static void EmitFloorClipAngle(
            StairParameters p, FlightSegment fl, double xMid, double yFace, double zFloor,
            string asmPre, int asmNo, string stringerTag, int idx, StairGeometryResult res)
        {
            double len = Math.Max(40.0, p.ClipAngleLength);
            string mat = string.IsNullOrEmpty(p.ClipAngleMaterial) ? p.StringerMaterial : p.ClipAngleMaterial;
            string cls = string.IsNullOrEmpty(p.ClipAngleClass) ? "6" : p.ClipAngleClass;
            string name = string.IsNullOrEmpty(p.ClipAngleName) ? "KOSEBENT" : p.ClipAngleName;
            string pre = string.IsNullOrEmpty(p.ClipAnglePartPrefix) ? "KS" : p.ClipAnglePartPrefix;
            int no = p.ClipAnglePartStart > 0 ? p.ClipAnglePartStart : 1;
            string tag = "ANG_BOT_" + idx;

            Point3 st = fl.ToWorld(xMid - len / 2.0, yFace, zFloor);
            Point3 en = fl.ToWorld(xMid + len / 2.0, yFace, zFloor);
            res.Beams.Add(new BeamSpec
            {
                Start = st,
                End = en,
                Profile = p.ClipAngleProfile,
                Material = mat,
                Name = name,
                PartPrefix = pre,
                PartStartNumber = no,
                AssemblyPrefix = asmPre,
                AssemblyStartNumber = asmNo,
                Class = cls,
                PlanePosition = BeamPlane.Middle,
                DepthPosition = BeamDepth.Front,
                Rotation = ProfileRotation.Top,
                Role = BeamRole.Generic,
                AssemblyGroup = "STRINGER",
                IsGroupMainPart = false,
                PartTag = tag
            });

            if (p.BoltMode != BoltCreationMode.None)
            {
                Point3 mid = fl.ToWorld(xMid, yFace, zFloor);
                Point3 mid2 = fl.ToWorld(xMid + 100.0, yFace, zFloor);
                EmitPlateBolts(
                    p, mid, mid2, ProfileRotation.Top,
                    p.BoltDistX, "0", p.BoltDeleteList,
                    tag, string.IsNullOrEmpty(stringerTag) ? tag : stringerTag, 60.0, res);
            }
        }

        private static void EmitBeamClipAngle(
            StairParameters p, double cx, double cy, double cz, Vector3 dirX, bool vertical,
            string asmPre, int asmNo, string stringerTag, int idx, StairGeometryResult res)
        {
            double len = Math.Max(40.0, p.ClipAngleLength);
            string mat = string.IsNullOrEmpty(p.ClipAngleMaterial) ? p.StringerMaterial : p.ClipAngleMaterial;
            string cls = string.IsNullOrEmpty(p.ClipAngleClass) ? "6" : p.ClipAngleClass;
            string name = string.IsNullOrEmpty(p.ClipAngleName) ? "KOSEBENT" : p.ClipAngleName;
            string pre = string.IsNullOrEmpty(p.ClipAnglePartPrefix) ? "KS" : p.ClipAnglePartPrefix;
            int no = p.ClipAnglePartStart > 0 ? p.ClipAnglePartStart : 1;
            string tag = (vertical ? "ANG_TOP_" : "ANG_BOT_") + idx;

            Vector3 ux = (dirX.Length > 1e-6) ? new Vector3(dirX.X, dirX.Y, 0).Normalized() : new Vector3(1, 0, 0);
            Point3 st = vertical
                ? new Point3(cx, cy, cz - len / 2.0)
                : new Point3(cx - ux.X * (len / 2.0), cy - ux.Y * (len / 2.0), cz);
            Point3 en = vertical
                ? new Point3(cx, cy, cz + len / 2.0)
                : new Point3(cx + ux.X * (len / 2.0), cy + ux.Y * (len / 2.0), cz);

            res.Beams.Add(new BeamSpec
            {
                Start = st,
                End = en,
                Profile = p.ClipAngleProfile,
                Material = mat,
                Name = name,
                PartPrefix = pre,
                PartStartNumber = no,
                AssemblyPrefix = asmPre,
                AssemblyStartNumber = asmNo,
                Class = cls,
                PlanePosition = BeamPlane.Middle,
                DepthPosition = BeamDepth.Middle,
                Rotation = ProfileRotation.Top,
                Role = BeamRole.Generic,
                AssemblyGroup = "STRINGER",
                IsGroupMainPart = false,
                PartTag = tag
            });

            if (p.BoltMode != BoltCreationMode.None)
            {
                Point3 p2 = vertical ? new Point3(cx, cy, cz + 100.0) : new Point3(cx + ux.X * 100.0, cy + ux.Y * 100.0, cz);
                EmitPlateBolts(
                    p, new Point3(cx, cy, cz), p2,
                    vertical ? ProfileRotation.Front : ProfileRotation.Top,
                    p.BoltDistX, "0", p.BoltDeleteList,
                    tag, string.IsNullOrEmpty(stringerTag) ? tag : stringerTag, 60.0, res);
            }
        }

        private static void EmitStringerTopConnection(
            StairParameters p, FlightSegment fl, double ySide, double sideSign, double tPlate,
            double topEndX, double topEndZCenter, double topSeatZ,
            string asmPre, int asmNo, string strTag, int idx, StairGeometryResult res)
        {
            if (p.StringerTopConn == StringerTopConnType.EndPlate)
            {
                Point3 epCenter = fl.ToWorld(topEndX, ySide, topEndZCenter);
                EmitVerticalEndPlate(p, epCenter.X, epCenter.Y, epCenter.Z, fl.DirX, asmPre, asmNo, idx, res);
            }
            else if (p.StringerTopConn == StringerTopConnType.ClipAngle)
            {
                Point3 angCenter = fl.ToWorld(topEndX, ySide + sideSign * (tPlate / 2.0), topEndZCenter);
                EmitBeamClipAngle(p, angCenter.X, angCenter.Y, angCenter.Z, fl.DirX, true, asmPre, asmNo, strTag, idx, res);
            }
            else if (p.StringerTopConn == StringerTopConnType.BearingPlate)
            {
                double xSeat = topEndX - p.BasePlateLength * 0.45;
                Point3 seatCenter = fl.ToWorld(xSeat, ySide, topSeatZ);
                EmitStringerBasePlate(p, seatCenter.X, seatCenter.Y, seatCenter.Z, fl.DirX, asmPre, asmNo, idx + 500, res);
            }
        }

        private static void EmitPlateBolts(
            StairParameters p, Point3 firstPos, Point3 secondPos, ProfileRotation rot,
            string distXSpec, string distYSpec, string deleteSpec,
            string primaryTag, string secondaryTag, double cutLength, StairGeometryResult res)
        {
            List<double> xs, ys;
            BoltGridHelper.BuildXY(distXSpec, distYSpec, deleteSpec, out xs, out ys);
            if (xs.Count == 0) return;

            res.Bolts.Add(new BoltSpec
            {
                FirstPosition = firstPos,
                SecondPosition = secondPos,
                Rotation = rot,
                BoltSize = p.BoltDiameter > 0 ? p.BoltDiameter : 16.0,
                BoltStandard = string.IsNullOrEmpty(p.BoltStandard) ? "8.8XOX" : p.BoltStandard,
                Tolerance = p.BoltTolerance >= 0 ? p.BoltTolerance : 2.0,
                CutLength = Math.Max(40.0, cutLength),
                CreateBolts = (p.BoltMode == BoltCreationMode.BoltsAndHoles),
                DistX = xs,
                DistY = ys,
                PrimaryPartTag = primaryTag,
                SecondaryPartTag = secondaryTag
            });
        }

        private static void AddSeatGussetPlate(
            StairParameters p, FlightSegment fl, int stepIdx, double yOff, double fh, double s, double zFlat,
            double seatThk, double seatChamf,
            string mat, string cls, string name, string partPre, int partNo, string asmPre, int asmNo,
            StairGeometryResult res)
        {
            double xFrontTread = stepIdx * fl.Going - p.TreadNosing;
            double xBackTread = (stepIdx + 1) * fl.Going;
            double zTreadTop = (stepIdx + 1) * fl.RiserHeight;
            double gap = Math.Max(0.0, p.SeatPlateGap);

            double xFrontIn, xBackIn, zUnderTread;
            if (p.TreadType == TreadType.UBentPlate)
            {
                double tU = p.UBentThickness > 0 ? p.UBentThickness : 2.0;
                xFrontIn = xFrontTread + tU + gap;
                xBackIn = xBackTread - tU - gap;
                zUnderTread = zTreadTop - tU - p.SupportZGap;
            }
            else
            {
                xFrontIn = xFrontTread + gap;
                xBackIn = xBackTread - gap;
                zUnderTread = zTreadTop - fh - p.SupportZGap;
            }

            if (xBackIn - xFrontIn < 5.0) return;

            double zBotFrontRaw = Math.Min(s * xFrontIn - fh, zFlat);
            double zBotBackRaw = Math.Min(s * xBackIn - fh, zFlat);
            double zBotFront = (fl.IsBottomFlight && zBotFrontRaw < fl.FloorZ) ? fl.FloorZ : zBotFrontRaw;
            double zBotBack = (fl.IsBottomFlight && zBotBackRaw < fl.FloorZ) ? fl.FloorZ : zBotBackRaw;

            if (zUnderTread - zBotFront < 1.0) return;

            double maxHorizChamf = Math.Max(0.0, (xBackIn - xFrontIn) * 0.49);
            double frontVertH = zUnderTread - zBotFront;
            double backVertH = zUnderTread - zBotBack;
            double frontChamf = Math.Min(seatChamf, Math.Min(maxHorizChamf, Math.Max(0.0, frontVertH - 0.5)));
            double backChamf = (backVertH > 1.0)
                ? Math.Min(seatChamf, Math.Min(maxHorizChamf, Math.Max(0.0, backVertH - 0.5)))
                : 0.0;

            var detailed = new List<ContourPointSpec>();
            detailed.Add(new ContourPointSpec(fl.ToWorld(xFrontIn, yOff, zBotFront), 0.0));

            if (fl.IsBottomFlight && zBotFrontRaw < fl.FloorZ && zBotBackRaw > fl.FloorZ)
            {
                double xFloor = (fh + fl.FloorZ) / s;
                if (xFloor > xFrontIn + 1.0 && xFloor < xBackIn - 1.0)
                    detailed.Add(new ContourPointSpec(fl.ToWorld(xFloor, yOff, fl.FloorZ), 0.0));
            }

            double xKnee = (zFlat + fh) / s;
            if (xKnee > xFrontIn + 1.0 && xKnee < xBackIn - 1.0 && zFlat > fl.FloorZ)
                detailed.Add(new ContourPointSpec(fl.ToWorld(xKnee, yOff, zFlat), 0.0));

            if (backVertH > 2.0)
            {
                detailed.Add(new ContourPointSpec(fl.ToWorld(xBackIn, yOff, zBotBack), 0.0));
                detailed.Add(new ContourPointSpec(fl.ToWorld(xBackIn, yOff, zUnderTread), backChamf));
            }
            else
            {
                detailed.Add(new ContourPointSpec(fl.ToWorld(xBackIn, yOff, zUnderTread), 0.0));
            }

            detailed.Add(new ContourPointSpec(fl.ToWorld(xFrontIn, yOff, zUnderTread), frontChamf));

            var plainPts = new List<Point3>(detailed.Count);
            foreach (var dp in detailed) plainPts.Add(dp.Point);

            res.Plates.Add(new ContourPlateSpec
            {
                Points = plainPts,
                DetailedPoints = detailed,
                Thickness = seatThk,
                Material = mat,
                Name = name,
                PartPrefix = partPre,
                PartStartNumber = partNo,
                AssemblyPrefix = asmPre,
                AssemblyStartNumber = asmNo,
                Class = cls,
                DepthPosition = BeamDepth.Middle,
                AssemblyGroup = "STRINGER",
                IsGroupMainPart = false
            });
        }

        private static List<Point3> BuildSidePlateContour(
            FlightSegment fl, StairLayoutPlan plan, StairParameters p, double ySide,
            double plateDepth, double topProj, double waist, bool sawtooth, double zFloorCut,
            bool miterStart, bool miterEnd, out double floorMidX, out bool emitFloorBp,
            out double topEndX, out double topEndZCenter, out double topSeatZ)
        {
            double s = fl.RiserHeight / fl.Going;
            double alpha = Math.Atan(s);
            double cosA = Math.Cos(alpha);
            double sinA = Math.Sin(alpha);
            double halfTan = Math.Tan(alpha / 2.0);
            double run = fl.RunLength;
            double nosing = p.TreadNosing;

            Func<double, double> zTopStraight = x => s * (x + nosing) + fl.RiserHeight + topProj / cosA;
            Func<double, double> zBotFn = sawtooth
                ? (Func<double, double>)(x => s * x - waist / cosA)
                : (Func<double, double>)(x => zTopStraight(x) - plateDepth / cosA);

            double x0 = sawtooth ? 0.0 : -nosing;
            double zTop0 = sawtooth ? fl.RiserHeight : zTopStraight(x0);
            double zBot0 = zBotFn(x0);
            double zBotRun = zBotFn(run);
            double zTopRun = sawtooth ? (fl.TreadCount * fl.RiserHeight) : zTopStraight(run);
            double zSlabLoc = fl.RiserCount * fl.RiserHeight;
            double zFloorRef = zFloorCut + p.PlateStartZOffset;

            floorMidX = x0 + 100.0;
            emitFloorBp = false;
            topEndX = run;
            topEndZCenter = 0.5 * (zTopRun + zBotRun);
            topSeatZ = zBotRun;

            var pts = new List<Point3>();
            Point3? extraTopStart = null;
            bool skipTopStartDefault = false;

            // --- 1) BASLANGIC (ALT UC) KONTURU ---
            if (fl.IsBottomFlight)
            {
                PlateStartEndStyle stStyle = p.PlateStartStyle;
                if (stStyle == PlateStartEndStyle.SquareCut)
                {
                    double dPerp = sawtooth ? (fl.RiserHeight * cosA + waist) : plateDepth;
                    double xSq = x0 + dPerp * sinA;
                    double zSq = zTop0 - dPerp * cosA;
                    if (xSq < run - 5.0)
                        pts.Add(fl.ToWorld(xSq, ySide, zSq));
                    else
                        pts.Add(fl.ToWorld(x0, ySide, zBot0));
                }
                else if (stStyle == PlateStartEndStyle.HorizontalFoot)
                {
                    double ext = p.PlateStartExt;
                    double xExt = Math.Min(x0 - ext, run - 5.0);
                    double zBotAtExt = zBotFn(xExt);
                    double zBase = (zBotAtExt < zFloorRef) ? zFloorRef : zBotAtExt;
                    bool foot = fl.FloorZ < -0.5 && NeedsFoot(zBot0, zFloorRef, s);
                    if (foot) AddPlateFoot(pts, fl, ySide, xExt, zFloorRef, x => zBotFn(Math.Max(x, x0)), out floorMidX);
                    else pts.Add(fl.ToWorld(xExt, ySide, zBase));
                    if (foot) { }
                    else if (zBotAtExt < zFloorRef && zBotRun > zFloorRef + 1.0)
                    {
                        double xFl = x0 + (zFloorRef - zBot0) / s;
                        if (xFl > xExt + 1.0 && xFl < run - 1.0)
                        {
                            pts.Add(fl.ToWorld(xFl, ySide, zFloorRef));
                            floorMidX = 0.5 * (xExt + xFl);
                        }
                        else
                        {
                            floorMidX = 0.5 * (xExt + Math.Max(x0, xExt));
                        }
                    }
                    else
                    {
                        floorMidX = 0.5 * (xExt + Math.Max(x0, xExt));
                    }
                    emitFloorBp = true;
                    if (ext > 0.5)
                    {
                        extraTopStart = fl.ToWorld(xExt, ySide, zTop0);
                    }
                    else
                    {
                        skipTopStartDefault = true;
                        extraTopStart = fl.ToWorld(xExt, ySide, sawtooth ? fl.RiserHeight : zTopStraight(xExt));
                    }
                }
                else if (stStyle == PlateStartEndStyle.SlabDropApron)
                {
                    double drop = p.PlateStartExt;
                    double zCut = zFloorRef - drop;
                    if (zBot0 < zCut)
                    {
                        double xFl = x0 + (zCut - zBot0) / s;
                        pts.Add(fl.ToWorld(x0, ySide, zCut));
                        if (xFl > x0 + 1.0 && xFl < run - 1.0 && zBotRun > zCut + 1.0)
                            pts.Add(fl.ToWorld(xFl, ySide, zCut));
                    }
                    else if (zBot0 - zCut > 0.5)
                    {
                        double xLug = x0 + Math.Min(120.0, run * 0.25);
                        pts.Add(fl.ToWorld(x0, ySide, zCut));
                        pts.Add(fl.ToWorld(xLug, ySide, zCut));
                        pts.Add(fl.ToWorld(xLug, ySide, zBotFn(xLug)));
                    }
                    else
                    {
                        pts.Add(fl.ToWorld(x0, ySide, zBot0));
                    }
                }
                else if (stStyle == PlateStartEndStyle.BevelToeCut)
                {
                    if (fl.FloorZ < -0.5 && NeedsFoot(zBot0, zFloorRef, s))
                    {
                        AddPlateFoot(pts, fl, ySide, x0, zFloorRef, zBotFn, out floorMidX);
                        emitFloorBp = true;
                    }
                    else if (zBot0 < zFloorRef)
                    {
                        double xFl = x0 + (zFloorRef - zBot0) / s;
                        pts.Add(fl.ToWorld(x0, ySide, zFloorRef));
                        if (xFl > x0 + 1.0 && xFl < run - 1.0 && zBotRun > zFloorRef + 1.0)
                        {
                            pts.Add(fl.ToWorld(xFl, ySide, zFloorRef));
                            floorMidX = 0.5 * (x0 + xFl);
                        }
                        emitFloorBp = true;
                    }
                    else
                    {
                        pts.Add(fl.ToWorld(x0, ySide, zBot0));
                    }
                    // On burun ust kosesini yatay kirp (zToeTop = ilk riht seviyesi)
                    double zToeTop = Math.Max(zFloorRef + 20.0, Math.Min(zTop0, fl.RiserHeight + p.PlateStartZOffset));
                    if (!sawtooth && zTop0 > zToeTop + 2.0)
                    {
                        extraTopStart = fl.ToWorld(x0, ySide, zToeTop);
                        skipTopStartDefault = true;
                    }
                }
                else if (stStyle == PlateStartEndStyle.BottomSeatedNotch)
                {
                    double drop = p.PlateStartExt;
                    double lugW = Math.Min(120.0, run * 0.25);
                    if (Math.Abs(drop) < 0.5)
                    {
                        if (fl.FloorZ < -0.5 && NeedsFoot(zBot0, zFloorRef, s))
                        {
                            AddPlateFoot(pts, fl, ySide, x0, zFloorRef, zBotFn, out floorMidX);
                            emitFloorBp = true;
                        }
                        else if (zBot0 < zFloorRef)
                        {
                            double xFl = x0 + (zFloorRef - zBot0) / s;
                            pts.Add(fl.ToWorld(x0, ySide, zFloorRef));
                            if (xFl > x0 + 1.0 && xFl < run - 1.0 && zBotRun > zFloorRef + 1.0)
                            {
                                pts.Add(fl.ToWorld(xFl, ySide, zFloorRef));
                                floorMidX = 0.5 * (x0 + xFl);
                            }
                            emitFloorBp = true;
                        }
                        else
                        {
                            pts.Add(fl.ToWorld(x0, ySide, zBot0));
                        }
                    }
                    else
                    {
                        double zNotchBot = Math.Min(zTop0 - 10.0, zFloorRef - drop);
                        pts.Add(fl.ToWorld(x0, ySide, zNotchBot));
                        pts.Add(fl.ToWorld(x0 + lugW, ySide, zNotchBot));
                        if (zBotFn(x0 + lugW) < zFloorRef)
                        {
                            double xFl = x0 + (zFloorRef - zBot0) / s;
                            pts.Add(fl.ToWorld(x0 + lugW, ySide, zFloorRef));
                            if (xFl > x0 + lugW + 1.0 && xFl < run - 1.0 && zBotRun > zFloorRef + 1.0)
                                pts.Add(fl.ToWorld(xFl, ySide, zFloorRef));
                        }
                        else
                        {
                            pts.Add(fl.ToWorld(x0 + lugW, ySide, zBotFn(x0 + lugW)));
                        }
                        floorMidX = x0 + lugW * 0.5;
                        emitFloorBp = true;
                    }
                }
                else
                {
                    // FloorCutPlumb (Varsayilan: Z = zFloorRef yatay zemin kesimi + x0 dikey on kesim)
                    if (fl.FloorZ < -0.5 && NeedsFoot(zBot0, zFloorRef, s))
                    {
                        AddPlateFoot(pts, fl, ySide, x0, zFloorRef, zBotFn, out floorMidX);
                        emitFloorBp = true;
                    }
                    else if (zBot0 < zFloorRef)
                    {
                        double xFl = x0 + (zFloorRef - zBot0) / s;
                        pts.Add(fl.ToWorld(x0, ySide, zFloorRef));
                        if (xFl > x0 + 1.0 && xFl < run - 1.0 && zBotRun > zFloorRef + 1.0)
                        {
                            pts.Add(fl.ToWorld(xFl, ySide, zFloorRef));
                            floorMidX = 0.5 * (x0 + xFl);
                        }
                        else
                        {
                            floorMidX = x0 + 100.0;
                        }
                        emitFloorBp = true;
                    }
                    else
                    {
                        pts.Add(fl.ToWorld(x0, ySide, zBot0));
                    }
                }
            }
            else if (miterStart && !sawtooth)
            {
                // Ara sahanliktan 2. kola gonyeli (bisector miter) gecis
                double zLandTopLoc = topProj;
                double zLandBotLoc = zLandTopLoc - plateDepth;
                double xTopMStart = -fl.Going - nosing - topProj * halfTan;
                double xBotMStart = -fl.Going - nosing + (plateDepth - topProj) * halfTan;
                pts.Add(fl.ToWorld(xBotMStart, ySide, zLandBotLoc));
                extraTopStart = fl.ToWorld(xTopMStart, ySide, zLandTopLoc);
                skipTopStartDefault = true;
            }
            else
            {
                double zStartBot = zBot0;
                if (plan.Landing != null && !sawtooth)
                {
                    double zLandBotLoc = topProj - plateDepth;
                    if (zLandBotLoc < zStartBot) zStartBot = zLandBotLoc;
                }
                pts.Add(fl.ToWorld(x0, ySide, zStartBot));
            }

            // --- 2) BITIS (UST UC) KONTURU ---
            if (miterEnd && !sawtooth)
            {
                // Ara sahanlik veya Ust sahanliga esit genislikte tam aciortay gonye birlesim
                double zLandTopLoc = zSlabLoc + topProj;
                double zLandBotLoc = zLandTopLoc - plateDepth;
                double xTopM = run - nosing - topProj * halfTan;
                double xBotM = run - nosing + (plateDepth - topProj) * halfTan;
                pts.Add(fl.ToWorld(xBotM, ySide, zLandBotLoc));
                pts.Add(fl.ToWorld(xTopM, ySide, zLandTopLoc));
            }
            else if (fl.IsTopFlight && plan.TopLanding == null)
            {
                PlateTopEndStyle endStyle = p.PlateEndStyle;
                // Duzeltme: Ust yatay uzanti / L-centik / ust kot hizali kesim tam bitis kotu (zSlabLoc + PlateEndZOffset) ile hizalanir!
                double zStubTop = zSlabLoc + p.PlateEndZOffset;
                // Testere disli sacta ust uzanti son basamagin govdesine bagli kalmali: oturma kotu son disin altinda baslar
                double zSeatMax = sawtooth ? 0.5 * (zTopRun + zBotRun) : double.MaxValue;
                double zStubBot = sawtooth ? zBotRun : (zStubTop - plateDepth);

                if (endStyle == PlateTopEndStyle.SquareCut)
                {
                    double dPerp = sawtooth ? waist : plateDepth;
                    double xSqEnd = run + dPerp * sinA;
                    double zSqEnd = zTopRun - dPerp * cosA;
                    pts.Add(fl.ToWorld(xSqEnd, ySide, zSqEnd));
                    if (!sawtooth)
                        pts.Add(fl.ToWorld(run, ySide, zTopRun));
                    topEndX = 0.5 * (run + xSqEnd);
                    topEndZCenter = 0.5 * (zTopRun + zSqEnd);
                    topSeatZ = zSqEnd;
                }
                else if (endStyle == PlateTopEndStyle.HorizontalStub)
                {
                    double ext = p.PlateEndExt;
                    double xEnd = Math.Max(x0 + 10.0, run + ext);
                    if (!sawtooth)
                    {
                        double xTopM = (zStubTop - fl.RiserHeight - topProj / cosA) / s - nosing;
                        double xBotM = (zStubBot - fl.RiserHeight - (topProj - plateDepth) / cosA) / s - nosing;

                        if (xEnd > xBotM + 0.5 && xBotM > x0 + 5.0)
                        {
                            pts.Add(fl.ToWorld(xBotM, ySide, zStubBot));
                            pts.Add(fl.ToWorld(xEnd, ySide, zStubBot));
                            topSeatZ = zStubBot;
                        }
                        else
                        {
                            double zBotEnd = zBotFn(xEnd);
                            pts.Add(fl.ToWorld(xEnd, ySide, zBotEnd));
                            topSeatZ = zBotEnd;
                        }

                        if (xEnd > xTopM + 0.5 && xTopM > x0 + 5.0)
                        {
                            pts.Add(fl.ToWorld(xEnd, ySide, zStubTop));
                            pts.Add(fl.ToWorld(xTopM, ySide, zStubTop));
                            topEndZCenter = 0.5 * (zStubTop + topSeatZ);
                        }
                        else
                        {
                            double zEndTop = Math.Min(zStubTop, zTopStraight(xEnd));
                            pts.Add(fl.ToWorld(xEnd, ySide, zEndTop));
                            topEndZCenter = 0.5 * (zEndTop + topSeatZ);
                        }
                        topEndX = xEnd;
                    }
                    else
                    {
                        if (ext > 0.5)
                        {
                            pts.Add(fl.ToWorld(run, ySide, zBotRun));
                            pts.Add(fl.ToWorld(xEnd, ySide, zBotRun));
                            pts.Add(fl.ToWorld(xEnd, ySide, zStubTop));
                            pts.Add(fl.ToWorld(run, ySide, zStubTop));
                            topEndX = xEnd;
                            topEndZCenter = 0.5 * (zStubTop + zBotRun);
                            topSeatZ = zBotRun;
                        }
                        else
                        {
                            double zBotEnd = zBotFn(xEnd);
                            pts.Add(fl.ToWorld(xEnd, ySide, zBotEnd));
                            pts.Add(fl.ToWorld(xEnd, ySide, zStubTop));
                            topEndX = xEnd;
                            topEndZCenter = 0.5 * (zStubTop + zBotEnd);
                            topSeatZ = zBotEnd;
                        }
                    }
                }
                else if (endStyle == PlateTopEndStyle.SeatedNotch)
                {
                    double ext = p.PlateEndExt;
                    double notchH = p.PlateNotchDepth;
                    double zSeat = Math.Min(zStubTop - notchH, zSeatMax);
                    double xTopM = sawtooth ? run : ((zStubTop - fl.RiserHeight - topProj / cosA) / s - nosing);

                    if (ext > 0.5)
                    {
                        double xWall = run;
                        double xEnd = run + ext;
                        double zBotWall = zBotFn(xWall);

                        if (zSeat > zBotWall + 0.5 && zSeat < zStubTop - 0.5)
                        {
                            pts.Add(fl.ToWorld(xWall, ySide, zBotWall));
                            pts.Add(fl.ToWorld(xWall, ySide, zSeat));
                            pts.Add(fl.ToWorld(xEnd, ySide, zSeat));
                            pts.Add(fl.ToWorld(xEnd, ySide, zStubTop));
                            if (!sawtooth && xTopM < xEnd - 0.5 && xTopM > x0 + 5.0)
                                pts.Add(fl.ToWorld(xTopM, ySide, zStubTop));
                            topSeatZ = zSeat;
                        }
                        else
                        {
                            double zBotEnd = (notchH > 0.5) ? Math.Min(zSeat, zBotWall) : zBotWall;
                            pts.Add(fl.ToWorld(xWall, ySide, zBotWall));
                            if (Math.Abs(zBotEnd - zBotWall) > 0.5)
                                pts.Add(fl.ToWorld(xWall, ySide, zBotEnd));
                            pts.Add(fl.ToWorld(xEnd, ySide, zBotEnd));
                            pts.Add(fl.ToWorld(xEnd, ySide, zStubTop));
                            if (!sawtooth && xTopM < xEnd - 0.5 && xTopM > x0 + 5.0)
                                pts.Add(fl.ToWorld(xTopM, ySide, zStubTop));
                            topSeatZ = zBotEnd;
                        }
                        if (sawtooth) pts.Add(fl.ToWorld(xWall, ySide, zStubTop));
                        topEndX = xEnd;
                        topEndZCenter = 0.5 * (zStubTop + topSeatZ);
                    }
                    else if (ext < -0.5)
                    {
                        double xWall = Math.Max(x0 + 10.0, run + ext);
                        double zBotWall = zBotFn(xWall);
                        if (zSeat > zBotWall + 0.5 && zSeat < zStubTop - 0.5)
                        {
                            pts.Add(fl.ToWorld(xWall, ySide, zBotWall));
                            pts.Add(fl.ToWorld(xWall, ySide, zSeat));
                            pts.Add(fl.ToWorld(run, ySide, zSeat));
                            pts.Add(fl.ToWorld(run, ySide, zStubTop));
                            if (!sawtooth && xTopM < run - 0.5 && xTopM > x0 + 5.0)
                                pts.Add(fl.ToWorld(xTopM, ySide, zStubTop));
                            topSeatZ = zSeat;
                        }
                        else
                        {
                            pts.Add(fl.ToWorld(run, ySide, zBotRun));
                            pts.Add(fl.ToWorld(run, ySide, zStubTop));
                            if (!sawtooth && xTopM < run - 0.5 && xTopM > x0 + 5.0)
                                pts.Add(fl.ToWorld(xTopM, ySide, zStubTop));
                            topSeatZ = zBotRun;
                        }
                        topEndX = run;
                        topEndZCenter = 0.5 * (zStubTop + topSeatZ);
                    }
                    else
                    {
                        pts.Add(fl.ToWorld(run, ySide, zBotRun));
                        pts.Add(fl.ToWorld(run, ySide, zStubTop));
                        if (!sawtooth && xTopM < run - 0.5 && xTopM > x0 + 5.0)
                            pts.Add(fl.ToWorld(xTopM, ySide, zStubTop));
                        topEndX = run;
                        topEndZCenter = 0.5 * (zStubTop + zBotRun);
                        topSeatZ = zBotRun;
                    }
                }
                else if (endStyle == PlateTopEndStyle.VerticalDropTab)
                {
                    // Kiris alin kulagi: dis dikey yuz kiris alnina tam sifir (x = run), kulak merdiven tarafinda (x <= run) kalir -> kirisin icine ASLA girmez!
                    double ext = p.PlateEndExt;
                    double dropH = p.PlateNotchDepth;
                    double xTopM = sawtooth ? run : ((zStubTop - fl.RiserHeight - topProj / cosA) / s - nosing);

                    if (ext > 0.5)
                    {
                        double xFace = run;
                        double xTabInner = Math.Max(x0 + 5.0, run - ext);
                        double zBotInner = zBotFn(xTabInner);
                        double zDropBot = Math.Min(zStubTop - 5.0, zBotInner - dropH);

                        pts.Add(fl.ToWorld(xTabInner, ySide, zBotInner));
                        if (Math.Abs(zDropBot - zBotInner) > 0.5)
                            pts.Add(fl.ToWorld(xTabInner, ySide, zDropBot));
                        pts.Add(fl.ToWorld(xFace, ySide, zDropBot));
                        pts.Add(fl.ToWorld(xFace, ySide, zStubTop));
                        if (!sawtooth && xTopM < xFace - 0.5 && xTopM > x0 + 5.0)
                            pts.Add(fl.ToWorld(xTopM, ySide, zStubTop));

                        topEndX = xFace;
                        topEndZCenter = 0.5 * (zStubTop + zDropBot);
                        topSeatZ = zDropBot;
                    }
                    else
                    {
                        double xFace = Math.Max(x0 + 10.0, run + ext);
                        double zBotFace = zBotFn(xFace);
                        double zEndTop = sawtooth ? zStubTop : Math.Min(zStubTop, zTopStraight(xFace));
                        pts.Add(fl.ToWorld(xFace, ySide, zBotFace));
                        pts.Add(fl.ToWorld(xFace, ySide, zEndTop));
                        if (!sawtooth && xTopM < xFace - 0.5 && xTopM > x0 + 5.0 && zStubTop <= zTopStraight(xFace) + 0.5)
                            pts.Add(fl.ToWorld(xTopM, ySide, zStubTop));

                        topEndX = xFace;
                        topEndZCenter = 0.5 * (zEndTop + zBotFace);
                        topSeatZ = zBotFace;
                    }
                }
                else if (endStyle == PlateTopEndStyle.FlushTopCut)
                {
                    pts.Add(fl.ToWorld(run, ySide, zBotRun));
                    if (!sawtooth)
                    {
                        double xTopM = (zStubTop - fl.RiserHeight - topProj / cosA) / s - nosing;
                        pts.Add(fl.ToWorld(run, ySide, zStubTop));
                        if (xTopM < run - 0.5 && xTopM > x0 + 5.0)
                            pts.Add(fl.ToWorld(xTopM, ySide, zStubTop));
                    }
                    else
                    {
                        pts.Add(fl.ToWorld(run, ySide, zStubTop));
                    }
                    topEndX = run;
                    topEndZCenter = 0.5 * (zStubTop + zBotRun);
                    topSeatZ = zBotRun;
                }
                else
                {
                    // PlumbCut (Varsayilan: x = run dikey kesim)
                    pts.Add(fl.ToWorld(run, ySide, zBotRun));
                    if (!sawtooth)
                        pts.Add(fl.ToWorld(run, ySide, zTopRun));
                }
            }
            else
            {
                // Ara sahanlik ic kosesi veya sawtooth bitisi: x = run dikey kesim
                pts.Add(fl.ToWorld(run, ySide, zBotRun));
                if (!sawtooth)
                    pts.Add(fl.ToWorld(run, ySide, zTopRun));
            }

            // --- 3) UST KENAR KAPANISI ---
            if (sawtooth)
            {
                // Uc uzatilmadiysa dikey kesim son disin ustune tasmaz (sifir kalinlikli cikinti Tekla'da gecersiz konturdur)
                if (topEndX <= run + 0.5 && zTopRun < zSlabLoc - 0.5)
                {
                    Point3 last = pts[pts.Count - 1];
                    double xl = (last.X - fl.Origin.X) * fl.DirX.X + (last.Y - fl.Origin.Y) * fl.DirX.Y;
                    if (xl <= run + 0.5 && last.Z - fl.Origin.Z > zTopRun + 0.5)
                    {
                        pts[pts.Count - 1] = fl.ToWorld(xl, ySide, zTopRun);
                        topEndZCenter = 0.5 * (zTopRun + topSeatZ);
                    }
                }
                for (int i = fl.TreadCount - 1; i >= 0; i--)
                {
                    double xFront = i * fl.Going;
                    double xBack = Math.Min((i + 1) * fl.Going, Math.Max(xFront + 1.0, topEndX));
                    double zTop = (i + 1) * fl.RiserHeight;
                    pts.Add(fl.ToWorld(xBack, ySide, zTop));
                    pts.Add(fl.ToWorld(xFront, ySide, zTop));
                }
                if (extraTopStart.HasValue)
                    pts.Add(extraTopStart.Value);
            }
            else
            {
                if (!skipTopStartDefault)
                    pts.Add(fl.ToWorld(x0, ySide, zTop0));
                if (extraTopStart.HasValue)
                    pts.Add(extraTopStart.Value);
            }

            return pts;
        }

        private static void GetLandingPlateElevations(
            StairParameters p, double landElev, FlightSegment connFlight,
            double plateDepth, double topProj, double waist, bool sawtooth,
            out double zLandTop, out double zLandBot)
        {
            if (!sawtooth)
            {
                // Duz yan limon saci: yatay sahanlikta da birebir ayni sac genisligi (plateDepth)
                zLandTop = landElev + topProj;
                zLandBot = zLandTop - plateDepth;
            }
            else
            {
                zLandTop = landElev;
                if (connFlight != null && connFlight.Going > 1e-6)
                {
                    double s = connFlight.RiserHeight / connFlight.Going;
                    double cosA = Math.Cos(Math.Atan(s));
                    double zBotMatch = connFlight.Origin.Z + s * connFlight.RunLength - waist / cosA;
                    zLandBot = Math.Min(zLandTop - waist, zBotMatch);
                }
                else
                {
                    zLandBot = zLandTop - waist;
                }
            }
        }

        private static void AddLandingSidePlates(
            StairParameters p, StairLayoutPlan plan, LandingSegment land,
            double tPlate, double plateDepth, double topProj, double waist, bool sawtooth,
            string name, string partPre, int partNo, string asmPre, int asmNo,
            StairGeometryResult res, ref bool isMainPlaced)
        {
            FlightSegment fl1 = plan.Flights.Count > 0 ? plan.Flights[0] : null;
            FlightSegment fl2 = plan.Flights.Count > 1 ? plan.Flights[1] : null;

            double zTop, zBot;
            GetLandingPlateElevations(p, land.Elevation, fl1, plateDepth, topProj, waist, sawtooth, out zTop, out zBot);

            double x1Top = land.MinX, x1Bot = land.MinX;
            double x2Top = land.MaxX, x2Bot = land.MaxX;
            if (!sawtooth && fl1 != null && fl1.Going > 1e-6)
            {
                double s = fl1.RiserHeight / fl1.Going;
                double halfTan = Math.Tan(Math.Atan(s) / 2.0);
                double miterEndAdvance = Math.Max(0.0, (plateDepth - topProj) * halfTan - p.TreadNosing);
                double landSpan = land.MaxX - land.MinX;
                if (landSpan > miterEndAdvance + 20.0)
                {
                    x1Top = land.MinX - p.TreadNosing - topProj * halfTan;
                    x1Bot = land.MinX - p.TreadNosing + (plateDepth - topProj) * halfTan;
                }
                if (land.IsStraightLanding && fl2 != null)
                {
                    double startRetreat = fl2.Going + p.TreadNosing + Math.Abs(topProj) * halfTan;
                    if (landSpan > miterEndAdvance + startRetreat + 30.0)
                    {
                        x2Top = land.MaxX - fl2.Going - p.TreadNosing - topProj * halfTan;
                        x2Bot = land.MaxX - fl2.Going - p.TreadNosing + (plateDepth - topProj) * halfTan;
                    }
                }
            }

            if (land.IsStraightLanding)
            {
                int slIdx = 0;
                foreach (double ySide in new[] { land.MinY - tPlate / 2.0, land.MaxY + tPlate / 2.0 })
                {
                    res.Plates.Add(new ContourPlateSpec
                    {
                        Points = new List<Point3>
                        {
                            new Point3(x1Bot, ySide, zBot),
                            new Point3(x2Bot, ySide, zBot),
                            new Point3(x2Top, ySide, zTop),
                            new Point3(x1Top, ySide, zTop)
                        },
                        Thickness = tPlate,
                        Material = p.StringerMaterial,
                        Name = name,
                        PartPrefix = partPre,
                        PartStartNumber = partNo,
                        AssemblyPrefix = asmPre,
                        AssemblyStartNumber = asmNo,
                        Class = p.StringerClass,
                        AssemblyGroup = "STRINGER",
                        IsGroupMainPart = !isMainPlaced,
                        PartTag = "STR_LPL_" + (slIdx++)
                    });
                    isMainPlaced = true;
                }
                return;
            }

            // Arka (dis) sahanlik kenar saci (90° ve 180° icin ortak)
            double xOut = land.MaxX + tPlate / 2.0;
            res.Plates.Add(new ContourPlateSpec
            {
                Points = new List<Point3>
                {
                    new Point3(xOut, land.MinY, zBot),
                    new Point3(xOut, land.MaxY, zBot),
                    new Point3(xOut, land.MaxY, zTop),
                    new Point3(xOut, land.MinY, zTop)
                },
                Thickness = tPlate,
                Material = p.StringerMaterial,
                Name = name,
                PartPrefix = partPre,
                PartStartNumber = partNo,
                AssemblyPrefix = asmPre,
                AssemblyStartNumber = asmNo,
                Class = p.StringerClass,
                AssemblyGroup = "STRINGER",
                IsGroupMainPart = !isMainPlaced,
                PartTag = "STR_LPL_BACK"
            });
            isMainPlaced = true;

            // 1. kol dis kenari ile ayni duzlemdeki sahanlik yan saci (gonyeli birlesimli)
            double yOut1 = land.TurnSign > 0 ? land.MinY - tPlate / 2.0 : land.MaxY + tPlate / 2.0;
            res.Plates.Add(new ContourPlateSpec
            {
                Points = new List<Point3>
                {
                    new Point3(x1Bot, yOut1, zBot),
                    new Point3(land.MaxX, yOut1, zBot),
                    new Point3(land.MaxX, yOut1, zTop),
                    new Point3(x1Top, yOut1, zTop)
                },
                Thickness = tPlate,
                Material = p.StringerMaterial,
                Name = name,
                PartPrefix = partPre,
                PartStartNumber = partNo,
                AssemblyPrefix = asmPre,
                AssemblyStartNumber = asmNo,
                Class = p.StringerClass,
                AssemblyGroup = "STRINGER",
                IsGroupMainPart = false,
                PartTag = "STR_LPL_S1"
            });

            // 180° U-sahanlikta 2. kol dis kenarindaki 3. cevre saci
            if (land.Is180)
            {
                double yOut2 = land.TurnSign > 0 ? land.MaxY + tPlate / 2.0 : land.MinY - tPlate / 2.0;
                res.Plates.Add(new ContourPlateSpec
                {
                    Points = new List<Point3>
                    {
                        new Point3(land.MinX, yOut2, zBot),
                        new Point3(land.MaxX, yOut2, zBot),
                        new Point3(land.MaxX, yOut2, zTop),
                        new Point3(land.MinX, yOut2, zTop)
                    },
                    Thickness = tPlate,
                    Material = p.StringerMaterial,
                    Name = name,
                    PartPrefix = partPre,
                    PartStartNumber = partNo,
                    AssemblyPrefix = asmPre,
                    AssemblyStartNumber = asmNo,
                    Class = p.StringerClass,
                    AssemblyGroup = "STRINGER",
                    IsGroupMainPart = false,
                    PartTag = "STR_LPL_S2"
                });
            }
        }

        private static void AddTopLandingSidePlates(
            StairParameters p, StairLayoutPlan plan, LandingSegment tl,
            double tPlate, double plateDepth, double topProj, double waist, bool sawtooth,
            string name, string partPre, int partNo, string asmPre, int asmNo,
            StairGeometryResult res, ref bool isMainPlaced)
        {
            FlightSegment topFl = null;
            for (int i = plan.Flights.Count - 1; i >= 0; i--)
            {
                if (plan.Flights[i].IsTopFlight && plan.Flights[i].TreadCount > 0)
                {
                    topFl = plan.Flights[i];
                    break;
                }
            }

            double zTop, zBot;
            GetLandingPlateElevations(p, tl.Elevation, topFl, plateDepth, topProj, waist, sawtooth, out zTop, out zBot);

            double topLen = Math.Max(1.0, p.TopLandingLength);
            double dTop = 0.0, dBot = 0.0;
            if (!sawtooth && topFl != null && topFl.Going > 1e-6)
            {
                double s = topFl.RiserHeight / topFl.Going;
                double halfTan = Math.Tan(Math.Atan(s) / 2.0);
                double miterEndAdvance = Math.Max(0.0, (plateDepth - topProj) * halfTan - p.TreadNosing);
                if (topLen > miterEndAdvance + 20.0)
                {
                    dTop = -p.TreadNosing - topProj * halfTan;
                    dBot = -p.TreadNosing + (plateDepth - topProj) * halfTan;
                }
            }

            double halfW = p.StairWidth / 2.0 + tPlate / 2.0;
            foreach (double sideSign in new[] { -1.0, 1.0 })
            {
                double yOff = sideSign * halfW;
                Point3 pBotStart = new Point3(
                    tl.EntryCenter.X + tl.DirX.X * dBot + tl.DirY.X * yOff,
                    tl.EntryCenter.Y + tl.DirX.Y * dBot + tl.DirY.Y * yOff,
                    zBot);
                Point3 pBotEnd = new Point3(
                    tl.EntryCenter.X + tl.DirX.X * topLen + tl.DirY.X * yOff,
                    tl.EntryCenter.Y + tl.DirX.Y * topLen + tl.DirY.Y * yOff,
                    zBot);
                Point3 pTopEnd = new Point3(
                    tl.EntryCenter.X + tl.DirX.X * topLen + tl.DirY.X * yOff,
                    tl.EntryCenter.Y + tl.DirX.Y * topLen + tl.DirY.Y * yOff,
                    zTop);
                Point3 pTopStart = new Point3(
                    tl.EntryCenter.X + tl.DirX.X * dTop + tl.DirY.X * yOff,
                    tl.EntryCenter.Y + tl.DirX.Y * dTop + tl.DirY.Y * yOff,
                    zTop);

                res.Plates.Add(new ContourPlateSpec
                {
                    Points = new List<Point3> { pBotStart, pBotEnd, pTopEnd, pTopStart },
                    Thickness = tPlate,
                    Material = p.StringerMaterial,
                    Name = name,
                    PartPrefix = partPre,
                    PartStartNumber = partNo,
                    AssemblyPrefix = asmPre,
                    AssemblyStartNumber = asmNo,
                    Class = p.StringerClass,
                    AssemblyGroup = "STRINGER",
                    IsGroupMainPart = !isMainPlaced,
                    PartTag = "STR_TLPL_" + (sideSign < 0 ? "R" : "L")
                });
                isMainPlaced = true;
            }
        }

        private static void AddWinderPerimeterPlates(
            StairParameters p, StairLayoutPlan plan, List<WinderStep> winders,
            double tPlate, double plateDepth, double topProj, double waist, bool sawtooth,
            string name, string partPre, int partNo, string asmPre, int asmNo,
            StairGeometryResult res, ref bool isMainPlaced)
        {
            double s = plan.RiserInfo.RiserHeight / Math.Max(1.0, plan.RiserInfo.ActualGoing);
            double cosA = Math.Cos(Math.Atan(s));
            double zMin = sawtooth
                ? (winders[0].TopZ - waist / cosA)
                : (winders[0].TopZ + topProj - plateDepth);
            double zMax = sawtooth
                ? winders[winders.Count - 1].TopZ
                : (winders[winders.Count - 1].TopZ + topProj);
            double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;
            foreach (var w in winders)
                foreach (var pt in w.Polygon)
                {
                    if (pt.X < minX) minX = pt.X;
                    if (pt.X > maxX) maxX = pt.X;
                    if (pt.Y < minY) minY = pt.Y;
                    if (pt.Y > maxY) maxY = pt.Y;
                }
            double xOut = maxX + tPlate / 2.0;
            res.Plates.Add(new ContourPlateSpec
            {
                Points = new List<Point3>
                {
                    new Point3(xOut, minY, zMin),
                    new Point3(xOut, maxY, zMin),
                    new Point3(xOut, maxY, zMax),
                    new Point3(xOut, minY, zMax)
                },
                Thickness = tPlate,
                Material = p.StringerMaterial,
                Name = name,
                PartPrefix = partPre,
                PartStartNumber = partNo,
                AssemblyPrefix = asmPre,
                AssemblyStartNumber = asmNo,
                Class = p.StringerClass,
                AssemblyGroup = "STRINGER",
                IsGroupMainPart = !isMainPlaced,
                PartTag = "STR_WPL_OUT"
            });
            isMainPlaced = true;
        }

        private static double GetEffectiveTreadDepth(StairParameters p)
        {
            if (p.TreadType == TreadType.UBentPlate)
                return Math.Max(p.UBentFrontLip, p.UBentBackLip);
            double h, w;
            ProfileDimensionParser.Parse(p.TreadFrameProfile, out h, out w);
            double frameH = (p.TreadFrameRotation == ProfileRotation.Front || p.TreadFrameRotation == ProfileRotation.Back) ? w : h;
            double coverH = p.TreadCoverEnabled && p.TreadCoverThickness > 0 ? p.TreadCoverThickness : 0.0;
            return frameH + coverH;
        }

        private static double GetEffectiveLandingDepth(StairParameters p, bool isTop)
        {
            string prof = isTop
                ? (string.IsNullOrEmpty(p.TopLandingFrameProfile) ? p.TreadFrameProfile : p.TopLandingFrameProfile)
                : (string.IsNullOrEmpty(p.LandingFrameProfile) ? p.TreadFrameProfile : p.LandingFrameProfile);
            ProfileRotation rot = isTop ? p.TopLandingFrameRotation : p.LandingFrameRotation;
            double cover = isTop
                ? (p.TopLandingPlateEnabled && p.TopLandingPlateThickness > 0 ? p.TopLandingPlateThickness : 0.0)
                : (p.LandingPlateEnabled && p.LandingPlateThickness > 0 ? p.LandingPlateThickness : 0.0);
            double h, w;
            ProfileDimensionParser.Parse(prof, out h, out w);
            double frameH = (rot == ProfileRotation.Front || rot == ProfileRotation.Back) ? w : h;
            return frameH + cover;
        }

        private static double Clamp(double val, double min, double max)
        {
            if (max < min) return min;
            return val < min ? min : (val > max ? max : val);
        }
    }
}
