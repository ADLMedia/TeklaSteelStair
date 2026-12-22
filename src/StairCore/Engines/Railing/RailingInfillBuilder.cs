using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines.Railing
{
    /// <summary>
    /// Korkuluk dolgu sistemlerini uretir:
    /// - Dikey Parmakliklar (Alt-Ust Kayit arasi)
    /// - Basamaga Dogrudan Dikilen Parmakliklar (her basamaga 1..4 adet)
    /// - Kaset Cerceveli Hasir Tel / Perfore Sac Panel (cevre cercevesi + panel + 4 baglanti kulakcigi/civata)
    /// - Cam Panel Korkuluk (egimli trapez cam + 4 cam tutucu D-klips)
    /// - Tekmelik / Supurgelik (Kickplate)
    /// </summary>
    internal static class RailingInfillBuilder
    {
        public static void EmitInfillAndKickplate(RailRunContext ctx, List<RailNode> chain, List<PostPlacement> posts)
        {
            StairParameters p = ctx.Params;

            if (p.RailingInfill == RailingInfillType.VerticalBalusters || p.RailingInfill == RailingInfillType.RailsAndBalusters)
                EmitBayBalusters(ctx, posts);
            else if (p.RailingInfill == RailingInfillType.StepMountedBalusters)
                EmitStepMountedBalusters(ctx, chain);
            else if (p.RailingInfill == RailingInfillType.FramedMeshPanel)
                EmitFramedMeshPanels(ctx, posts);
            else if (p.RailingInfill == RailingInfillType.GlassPanel)
                EmitGlassPanels(ctx, posts);

            EmitKickplate(ctx, chain);
        }

        private static void EmitBayBalusters(RailRunContext ctx, List<PostPlacement> posts)
        {
            StairParameters p = ctx.Params;
            double kickTop = (p.RailingKickplateMode != RailingKickplateMode.None)
                ? (Math.Max(0.0, p.RailingKickplateGap) + Math.Max(1.0, p.RailingKickplateHeight))
                : 120.0;
            double botBarClear = Math.Max(20.0, p.RailingBottomRailEnabled ? p.RailingBottomRailClearance : Math.Max(80.0, kickTop));
            double maxGap = Math.Max(20.0, p.RailingBalusterMaxGap);
            double latShift = RailingHelpers.GetRailLateralShift(ctx, ctx.SideSign);

            for (int i = 0; i < posts.Count - 1; i++)
            {
                PostPlacement a = posts[i];
                PostPlacement b = posts[i + 1];
                double horizLen = Math.Sqrt(Math.Pow(b.BasePt.X - a.BasePt.X, 2) + Math.Pow(b.BasePt.Y - a.BasePt.Y, 2));
                if (horizLen < maxGap * 0.8) continue;

                int divs = Math.Max(2, (int)Math.Ceiling(horizLen / maxGap));
                Vector3 segVec = (b.TopPt - a.TopPt).Normalized();
                Vector3 sideV = new Vector3(-segVec.Y, segVec.X, 0);
                sideV = sideV.Length < 1e-6 ? new Vector3(0, 1, 0) : sideV.Normalized();

                for (int k = 1; k < divs; k++)
                {
                    double t = (double)k / divs;
                    double bx = a.BasePt.X + t * (b.BasePt.X - a.BasePt.X) + a.OutNormal.X * latShift;
                    double by = a.BasePt.Y + t * (b.BasePt.Y - a.BasePt.Y) + a.OutNormal.Y * latShift;
                    double zBot = (a.BasePt.Z + t * (b.BasePt.Z - a.BasePt.Z)) + botBarClear + ctx.MidRailH * 0.5;
                    double zTop = (a.TopPt.Z + t * (b.TopPt.Z - a.TopPt.Z)) - ctx.TopRailH * 0.5;
                    if (zTop - zBot < 40.0) continue;

                    ctx.Result.Beams.Add(new BeamSpec
                    {
                        Start = new Point3(bx, by, zBot - 30.0),
                        End = new Point3(bx, by, zTop + 30.0),
                        Profile = ctx.BalProf,
                        Material = ctx.BalMat,
                        Name = ctx.BalName,
                        PartPrefix = ctx.BalPre,
                        PartStartNumber = ctx.BalNo,
                        AssemblyPrefix = ctx.AsmPrefix,
                        AssemblyStartNumber = ctx.AsmStart,
                        Class = ctx.BalCls,
                        PlanePosition = BeamPlane.Middle,
                        DepthPosition = BeamDepth.Middle,
                        Rotation = p.RailingBalusterRotation,
                        Role = BeamRole.RailingBaluster,
                        StartFitting = new PlaneSpec { Origin = new Point3(bx, by, zBot), AxisX = segVec, AxisY = sideV },
                        EndFitting = new PlaneSpec { Origin = new Point3(bx, by, zTop), AxisX = segVec, AxisY = sideV },
                        AssemblyGroup = ctx.AsmGroup,
                        IsGroupMainPart = false
                    });
                }
            }
        }

        /// <summary>
        /// Her basamaga dogrudan dikilen parmakliklar (1..4 adet/basamak), ustte egimli kupesteye gonye kesimli.
        /// </summary>
        private static void EmitStepMountedBalusters(RailRunContext ctx, List<RailNode> chain)
        {
            StairParameters p = ctx.Params;
            int perStep = Math.Max(1, Math.Min(4, p.RailingBalustersPerStep));
            double latDist = RailingHelpers.GetLateralOffsetFromCenter(p, ctx.FlightMount);
            double yOff = ctx.SideSign * latDist;
            double flightH = ctx.FlightHeight;

            for (int fIdx = 0; fIdx < ctx.Plan.Flights.Count; fIdx++)
            {
                FlightSegment fl = ctx.Plan.Flights[fIdx];
                double slope = fl.RiserHeight / Math.Max(1.0, fl.Going);
                Vector3 segVec = new Vector3(fl.DirX.X, fl.DirX.Y, slope).Normalized();
                Vector3 sideV = new Vector3(fl.DirY.X, fl.DirY.Y, 0).Normalized();
                double topLift = RailingHelpers.GetStraightPlateTopLift(p, ctx.FlightMount, false, slope);

                for (int s = 0; s < fl.TreadCount; s++)
                {
                    double zStep = (s + 1) * fl.RiserHeight;
                    for (int k = 0; k < perStep; k++)
                    {
                        double frac = (k + 0.5) / perStep;
                        double xLocal = s * fl.Going + frac * fl.Going;
                        Point3 basePt = fl.ToWorld(xLocal, yOff, zStep);
                        double zBot = basePt.Z + topLift;
                        // Egimli kupeste cizgisinin xLocal noktasindaki kotu
                        double zNosingLine = fl.Origin.Z + slope * (xLocal + p.TreadNosing) + fl.RiserHeight;
                        double zTop = zNosingLine + flightH - ctx.TopRailH * 0.5;
                        if (zTop - zBot < 60.0) continue;

                        ctx.Result.Beams.Add(new BeamSpec
                        {
                            Start = new Point3(basePt.X, basePt.Y, zBot - 20.0),
                            End = new Point3(basePt.X, basePt.Y, zTop + 30.0),
                            Profile = ctx.BalProf,
                            Material = ctx.BalMat,
                            Name = ctx.BalName,
                            PartPrefix = ctx.BalPre,
                            PartStartNumber = ctx.BalNo,
                            AssemblyPrefix = ctx.AsmPrefix,
                            AssemblyStartNumber = ctx.AsmStart,
                            Class = ctx.BalCls,
                            PlanePosition = BeamPlane.Middle,
                            DepthPosition = BeamDepth.Middle,
                            Rotation = p.RailingBalusterRotation,
                            Role = BeamRole.RailingBaluster,
                            StartFitting = new PlaneSpec { Origin = new Point3(basePt.X, basePt.Y, zBot), AxisX = new Vector3(1, 0, 0), AxisY = new Vector3(0, 1, 0) },
                            EndFitting = new PlaneSpec { Origin = new Point3(basePt.X, basePt.Y, zTop), AxisX = segVec, AxisY = sideV },
                            AssemblyGroup = ctx.AsmGroup,
                            IsGroupMainPart = false
                        });
                    }
                }
            }
        }

        /// <summary>
        /// Kaset Cerceveli Hasir Tel / Perfore Sac Panel: dikmeler arasi cevre cercevesi + ic panel + 4 kulakcik/civata.
        /// </summary>
        private static void EmitFramedMeshPanels(RailRunContext ctx, List<PostPlacement> posts)
        {
            StairParameters p = ctx.Params;
            double gap = Math.Max(8.0, p.RailingPanelGap);
            double halfPost = Math.Max(ctx.PostH, ctx.PostW) * 0.5;
            double insetH = halfPost + gap;
            double botClear = Math.Max(80.0, p.RailingBottomRailEnabled ? p.RailingBottomRailClearance : 120.0);
            string frmProf = string.IsNullOrEmpty(p.RailingPanelFrameProfile) ? "L25*25*3" : p.RailingPanelFrameProfile;
            double panThk = p.RailingPanelThickness > 0.5 ? p.RailingPanelThickness : 3.0;
            string panMat = string.IsNullOrEmpty(p.RailingPanelMaterial) ? ctx.MidMat : p.RailingPanelMaterial;
            string panCls = string.IsNullOrEmpty(p.RailingPanelClass) ? "12" : p.RailingPanelClass;

            for (int i = 0; i < posts.Count - 1; i++)
            {
                PostPlacement a = posts[i];
                PostPlacement b = posts[i + 1];
                double dx = b.BasePt.X - a.BasePt.X, dy = b.BasePt.Y - a.BasePt.Y, dz = b.BasePt.Z - a.BasePt.Z;
                double hLen = Math.Sqrt(dx * dx + dy * dy);
                if (hLen < insetH * 2.0 + 80.0) continue;

                double t1 = insetH / hLen;
                double t2 = 1.0 - insetH / hLen;

                Point3 pBL = new Point3(a.BasePt.X + t1 * dx, a.BasePt.Y + t1 * dy, a.BasePt.Z + t1 * dz + botClear);
                Point3 pBR = new Point3(a.BasePt.X + t2 * dx, a.BasePt.Y + t2 * dy, a.BasePt.Z + t2 * dz + botClear);
                Point3 pTR = new Point3(a.TopPt.X + t2 * (b.TopPt.X - a.TopPt.X), a.TopPt.Y + t2 * (b.TopPt.Y - a.TopPt.Y), a.TopPt.Z + t2 * (b.TopPt.Z - a.TopPt.Z) - ctx.TopRailH - gap);
                Point3 pTL = new Point3(a.TopPt.X + t1 * (b.TopPt.X - a.TopPt.X), a.TopPt.Y + t1 * (b.TopPt.Y - a.TopPt.Y), a.TopPt.Z + t1 * (b.TopPt.Z - a.TopPt.Z) - ctx.TopRailH - gap);

                if (pTL.Z - pBL.Z < 80.0 || pTR.Z - pBR.Z < 80.0) continue;

                // 4 cevre cerceve profili (Alt, Ust, Sol, Sag)
                EmitPanelFrameBeam(ctx, pBL, pBR, frmProf);
                EmitPanelFrameBeam(ctx, pTL, pTR, frmProf);
                EmitPanelFrameBeam(ctx, pBL, pTL, frmProf);
                EmitPanelFrameBeam(ctx, pBR, pTR, frmProf);

                // Ic hasir / perfore sac plakasi
                ctx.Result.Plates.Add(new ContourPlateSpec
                {
                    Points = new List<Point3> { pBL, pBR, pTR, pTL },
                    Thickness = panThk,
                    Material = panMat,
                    Name = "KASET_PANEL",
                    PartPrefix = "PN",
                    PartStartNumber = 1,
                    AssemblyPrefix = ctx.AsmPrefix,
                    AssemblyStartNumber = ctx.AsmStart,
                    Class = panCls,
                    DepthPosition = BeamDepth.Middle,
                    AssemblyGroup = ctx.AsmGroup,
                    IsGroupMainPart = false
                });

                // 4 baglanti kulakcigi (sol-alt, sol-ust, sag-alt, sag-ust)
                Vector3 horizU = new Vector3(dx / hLen, dy / hLen, 0);
                EmitPanelTab(ctx, new Point3(a.BasePt.X, a.BasePt.Y, pBL.Z + 60.0), new Point3(pBL.X, pBL.Y, pBL.Z + 60.0), horizU, "TAB_" + i + "_0");
                EmitPanelTab(ctx, new Point3(a.BasePt.X, a.BasePt.Y, pTL.Z - 60.0), new Point3(pTL.X, pTL.Y, pTL.Z - 60.0), horizU, "TAB_" + i + "_1");
                EmitPanelTab(ctx, new Point3(b.BasePt.X, b.BasePt.Y, pBR.Z + 60.0), new Point3(pBR.X, pBR.Y, pBR.Z + 60.0), horizU, "TAB_" + i + "_2");
                EmitPanelTab(ctx, new Point3(b.BasePt.X, b.BasePt.Y, pTR.Z - 60.0), new Point3(pTR.X, pTR.Y, pTR.Z - 60.0), horizU, "TAB_" + i + "_3");
            }
        }

        /// <summary>
        /// Cam Panel Korkuluk: egimli trapez cam ContourPlate + dikme basina 2'ser adet (panel basina 4 adet) Cam D-Klipsi.
        /// </summary>
        private static void EmitGlassPanels(RailRunContext ctx, List<PostPlacement> posts)
        {
            StairParameters p = ctx.Params;
            double gap = Math.Max(10.0, p.RailingPanelGap);
            double halfPost = Math.Max(ctx.PostH, ctx.PostW) * 0.5;
            double insetH = halfPost + gap;
            double botClear = Math.Max(50.0, p.RailingBottomRailEnabled ? p.RailingBottomRailClearance : 80.0);
            double glassThk = p.RailingPanelThickness > 2.0 ? p.RailingPanelThickness : 12.0;
            string glassMat = string.IsNullOrEmpty(p.RailingPanelMaterial) ? "GLASS" : p.RailingPanelMaterial;
            string glassCls = string.IsNullOrEmpty(p.RailingPanelClass) ? "12" : p.RailingPanelClass;

            for (int i = 0; i < posts.Count - 1; i++)
            {
                PostPlacement a = posts[i];
                PostPlacement b = posts[i + 1];
                double dx = b.BasePt.X - a.BasePt.X, dy = b.BasePt.Y - a.BasePt.Y, dz = b.BasePt.Z - a.BasePt.Z;
                double hLen = Math.Sqrt(dx * dx + dy * dy);
                if (hLen < insetH * 2.0 + 80.0) continue;

                double t1 = insetH / hLen;
                double t2 = 1.0 - insetH / hLen;

                Point3 pBL = new Point3(a.BasePt.X + t1 * dx, a.BasePt.Y + t1 * dy, a.BasePt.Z + t1 * dz + botClear);
                Point3 pBR = new Point3(a.BasePt.X + t2 * dx, a.BasePt.Y + t2 * dy, a.BasePt.Z + t2 * dz + botClear);
                Point3 pTR = new Point3(a.TopPt.X + t2 * (b.TopPt.X - a.TopPt.X), a.TopPt.Y + t2 * (b.TopPt.Y - a.TopPt.Y), a.TopPt.Z + t2 * (b.TopPt.Z - a.TopPt.Z) - ctx.TopRailH - gap);
                Point3 pTL = new Point3(a.TopPt.X + t1 * (b.TopPt.X - a.TopPt.X), a.TopPt.Y + t1 * (b.TopPt.Y - a.TopPt.Y), a.TopPt.Z + t1 * (b.TopPt.Z - a.TopPt.Z) - ctx.TopRailH - gap);

                if (pTL.Z - pBL.Z < 80.0 || pTR.Z - pBR.Z < 80.0) continue;

                ctx.Result.Plates.Add(new ContourPlateSpec
                {
                    Points = new List<Point3> { pBL, pBR, pTR, pTL },
                    Thickness = glassThk,
                    Material = glassMat,
                    Name = "CAM_PANEL",
                    PartPrefix = "CM",
                    PartStartNumber = 1,
                    AssemblyPrefix = ctx.AsmPrefix,
                    AssemblyStartNumber = ctx.AsmStart,
                    Class = glassCls,
                    DepthPosition = BeamDepth.Middle,
                    AssemblyGroup = ctx.AsmGroup,
                    IsGroupMainPart = false
                });

                // 4 adet Cam D-Klips (panel basina 4 tutucu)
                Vector3 horizU = new Vector3(dx / hLen, dy / hLen, 0);
                EmitGlassClamp(ctx, new Point3(a.BasePt.X, a.BasePt.Y, pBL.Z + 110.0), horizU, +1);
                EmitGlassClamp(ctx, new Point3(a.BasePt.X, a.BasePt.Y, pTL.Z - 110.0), horizU, +1);
                EmitGlassClamp(ctx, new Point3(b.BasePt.X, b.BasePt.Y, pBR.Z + 110.0), horizU, -1);
                EmitGlassClamp(ctx, new Point3(b.BasePt.X, b.BasePt.Y, pTR.Z - 110.0), horizU, -1);
            }
        }

        private static void EmitPanelFrameBeam(RailRunContext ctx, Point3 s, Point3 e, string prof)
        {
            if (s.DistanceTo(e) < 10.0) return;
            ctx.Result.Beams.Add(new BeamSpec
            {
                Start = s,
                End = e,
                Profile = prof,
                Material = ctx.MidMat,
                Name = "KASET_CERC",
                PartPrefix = "KC",
                PartStartNumber = 1,
                AssemblyPrefix = ctx.AsmPrefix,
                AssemblyStartNumber = ctx.AsmStart,
                Class = ctx.MidCls,
                PlanePosition = BeamPlane.Middle,
                DepthPosition = BeamDepth.Middle,
                Rotation = ProfileRotation.Top,
                Role = BeamRole.RailingPanelFrame,
                AssemblyGroup = ctx.AsmGroup,
                IsGroupMainPart = false
            });
        }

        private static void EmitPanelTab(RailRunContext ctx, Point3 pPost, Point3 pFrame, Vector3 horizU, string tagSuffix)
        {
            if (pPost.DistanceTo(pFrame) < 4.0) return;
            ctx.Result.Beams.Add(new BeamSpec
            {
                Start = pPost,
                End = pFrame,
                Profile = "PL8*40",
                Material = ctx.MidMat,
                Name = "PANEL_KULAK",
                PartPrefix = "PK",
                PartStartNumber = 1,
                AssemblyPrefix = ctx.AsmPrefix,
                AssemblyStartNumber = ctx.AsmStart,
                Class = ctx.MidCls,
                PlanePosition = BeamPlane.Middle,
                DepthPosition = BeamDepth.Middle,
                Rotation = ProfileRotation.Top,
                Role = BeamRole.RailingBracket,
                AssemblyGroup = ctx.AsmGroup,
                IsGroupMainPart = false,
                PartTag = "RL_" + ctx.SideKey + "_" + tagSuffix
            });
        }

        private static void EmitGlassClamp(RailRunContext ctx, Point3 postPt, Vector3 horizU, int dirSign)
        {
            Point3 pEnd = new Point3(postPt.X + horizU.X * (dirSign * 55.0), postPt.Y + horizU.Y * (dirSign * 55.0), postPt.Z);
            ctx.Result.Beams.Add(new BeamSpec
            {
                Start = postPt,
                End = pEnd,
                Profile = "PL26*45",
                Material = ctx.TopMat,
                Name = "CAM_KLIPS",
                PartPrefix = "CK",
                PartStartNumber = 1,
                AssemblyPrefix = ctx.AsmPrefix,
                AssemblyStartNumber = ctx.AsmStart,
                Class = "3",
                PlanePosition = BeamPlane.Middle,
                DepthPosition = BeamDepth.Middle,
                Rotation = ProfileRotation.Top,
                Role = BeamRole.RailingBracket,
                AssemblyGroup = ctx.AsmGroup,
                IsGroupMainPart = false
            });
        }

        private static void EmitKickplate(RailRunContext ctx, List<RailNode> chain)
        {
            StairParameters p = ctx.Params;
            if (p.RailingKickplateMode == RailingKickplateMode.None || p.RailingKickplateHeight <= 1.0 || p.RailingKickplateThickness <= 0.5)
                return;

            double kGap = Math.Max(0.0, p.RailingKickplateGap);
            double kH = p.RailingKickplateHeight;
            double kThk = p.RailingKickplateThickness;
            string kCls = string.IsNullOrEmpty(p.RailingKickplateClass) ? ctx.TopCls : p.RailingKickplateClass;
            string kName = string.IsNullOrEmpty(p.RailingKickplateName) ? "TEKMELIK" : p.RailingKickplateName;
            string kPre = string.IsNullOrEmpty(p.RailingKickplatePartPrefix) ? "KT" : p.RailingKickplatePartPrefix;

            for (int i = 0; i < chain.Count - 1; i++)
            {
                RailNode a = chain[i];
                RailNode b = chain[i + 1];
                bool isFlat = a.IsLanding && b.IsLanding && Math.Abs(a.BasePt.Z - b.BasePt.Z) < 1.0;
                if (p.RailingKickplateMode == RailingKickplateMode.LandingsOnly && !isFlat) continue;
                if (a.BasePt.DistanceTo(b.BasePt) < 20.0) continue;

                RailingMountType segMount = isFlat ? ctx.LandingMount : ctx.FlightMount;
                double hLen = Math.Sqrt(Math.Pow(b.BasePt.X - a.BasePt.X, 2) + Math.Pow(b.BasePt.Y - a.BasePt.Y, 2));
                double slp = (hLen > 1e-6) ? (b.BasePt.Z - a.BasePt.Z) / hLen : 0.0;
                double lift = RailingHelpers.GetStraightPlateTopLift(p, segMount, isFlat, slp);

                ctx.Result.Plates.Add(new ContourPlateSpec
                {
                    Points = new List<Point3>
                    {
                        new Point3(a.BasePt.X, a.BasePt.Y, a.BasePt.Z + lift + kGap),
                        new Point3(b.BasePt.X, b.BasePt.Y, b.BasePt.Z + lift + kGap),
                        new Point3(b.BasePt.X, b.BasePt.Y, b.BasePt.Z + lift + kGap + kH),
                        new Point3(a.BasePt.X, a.BasePt.Y, a.BasePt.Z + lift + kGap + kH)
                    },
                    Thickness = kThk,
                    Material = ctx.TopMat,
                    Name = kName,
                    PartPrefix = kPre,
                    PartStartNumber = 1,
                    AssemblyPrefix = ctx.AsmPrefix,
                    AssemblyStartNumber = ctx.AsmStart,
                    Class = kCls,
                    DepthPosition = BeamDepth.Middle,
                    AssemblyGroup = ctx.AsmGroup,
                    IsGroupMainPart = false
                });
            }
        }
    }
}
