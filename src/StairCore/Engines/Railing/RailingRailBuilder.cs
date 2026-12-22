using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines.Railing
{
    /// <summary>
    /// Ust kupeste, alt kayit, ara kayitlar (esit veya manuel kot listesi), ofsetli tutunma kupestesi (GrabRail),
    /// sadece duvar kupestesi (WallHandrailOnly), 5 uc donusu (Kapali U-Donus dahil) ve uc tapalarini uretir.
    /// </summary>
    internal static class RailingRailBuilder
    {
        public static void EmitTopHandrail(RailRunContext ctx, List<RailNode> chain)
        {
            StairParameters p = ctx.Params;
            double latShift = (p.RailingRailMountStyle == RailingRailMountStyle.FaceMountedInner || p.RailingRailMountStyle == RailingRailMountStyle.FaceMountedOuter)
                ? RailingHelpers.GetRailLateralShift(ctx, ctx.SideSign)
                : 0.0;

            var baseTopPts = RailingPathBuilder.BuildElevatedRailPolyline(p, chain, -ctx.TopRailH * 0.5, latShift);
            var topPts = ApplyEndReturnStyles(p, chain, baseTopPts, latShift);

            EmitRailChain(ctx, topPts, ctx.TopProf, ctx.TopMat, ctx.TopCls, ctx.TopName, ctx.TopPre, ctx.TopNo,
                p.RailingTopRotation, BeamRole.RailingHandrail);

            // Duvara donus flansi
            if (p.RailingStartEndStyle == RailingEndStyle.WallReturn && topPts.Count >= 2)
                EmitWallFlangePlate(ctx, topPts[0], chain[0].OutNormal, "START");
            if (p.RailingTopEndStyle == RailingEndStyle.WallReturn && topPts.Count >= 2)
                EmitWallFlangePlate(ctx, topPts[topPts.Count - 1], chain[chain.Count - 1].OutNormal, "END");

            // Opsiyonel uc tapalari (End Cap Plates)
            if (p.RailingEndCapsEnabled && topPts.Count >= 2)
            {
                if (p.RailingStartEndStyle == RailingEndStyle.StraightCut || p.RailingStartEndStyle == RailingEndStyle.HorizontalExtension)
                    EmitEndCapPlate(ctx, topPts[0], (topPts[1] - topPts[0]).Normalized(), ctx.TopRailH, ctx.TopRailW, "CAP_S");
                if (p.RailingTopEndStyle == RailingEndStyle.StraightCut || p.RailingTopEndStyle == RailingEndStyle.HorizontalExtension)
                    EmitEndCapPlate(ctx, topPts[topPts.Count - 1], (topPts[topPts.Count - 1] - topPts[topPts.Count - 2]).Normalized(), ctx.TopRailH, ctx.TopRailW, "CAP_E");
            }
        }

        public static void EmitBottomAndMidRails(RailRunContext ctx, List<RailNode> chain, List<PostPlacement> posts)
        {
            StairParameters p = ctx.Params;
            double latShift = RailingHelpers.GetRailLateralShift(ctx, ctx.SideSign);
            bool buttBetween = (p.RailingRailMountStyle == RailingRailMountStyle.ButtBetweenPosts);

            double kickTop = (p.RailingKickplateMode != RailingKickplateMode.None)
                ? (Math.Max(0.0, p.RailingKickplateGap) + Math.Max(1.0, p.RailingKickplateHeight))
                : 120.0;

            bool needBottomRail = p.RailingBottomRailEnabled
                || p.RailingInfill == RailingInfillType.VerticalBalusters
                || p.RailingInfill == RailingInfillType.RailsAndBalusters;

            double botClear = Math.Max(20.0, p.RailingBottomRailEnabled ? p.RailingBottomRailClearance : Math.Max(80.0, kickTop));

            if (needBottomRail)
            {
                if (buttBetween)
                    EmitButtBetweenPostRails(ctx, posts, botClear, true, BeamRole.RailingBottomRail);
                else
                {
                    var botPts = BuildConstantOffsetFromBasePolyline(chain, botClear, latShift);
                    EmitRailChain(ctx, botPts, ctx.MidProf, ctx.MidMat, ctx.MidCls, ctx.MidName, ctx.MidPre, ctx.MidNo,
                        p.RailingMidRotation, BeamRole.RailingBottomRail);
                }
            }

            if (p.RailingInfill != RailingInfillType.HorizontalRails && p.RailingInfill != RailingInfillType.RailsAndBalusters)
                return;

            // Manuel kot listesi ("250 550 850") varsa onu kullan, yoksa esit bolme
            List<double> manualH = RailingHelpers.ParseTeklaNumberList(p.RailingMidHeightsList);
            if (manualH.Count > 0)
            {
                for (int k = 0; k < manualH.Count; k++)
                {
                    double hVal = manualH[k];
                    if (hVal < 10.0) continue;
                    if (buttBetween)
                        EmitButtBetweenPostRails(ctx, posts, hVal, true, BeamRole.RailingMidRail);
                    else
                    {
                        var midPts = BuildConstantOffsetFromBasePolyline(chain, hVal, latShift);
                        EmitRailChain(ctx, midPts, ctx.MidProf, ctx.MidMat, ctx.MidCls, ctx.MidName, ctx.MidPre, ctx.MidNo,
                            p.RailingMidRotation, BeamRole.RailingMidRail);
                    }
                }
                return;
            }

            int nMid = Math.Max(0, Math.Min(8, p.RailingMidRailCount));
            double zStart = needBottomRail ? (botClear + ctx.MidRailH) : kickTop;
            for (int k = 1; k <= nMid; k++)
            {
                double frac = (double)k / (nMid + 1);
                if (buttBetween)
                {
                    EmitButtBetweenPostFractionalRails(ctx, posts, zStart, frac, BeamRole.RailingMidRail);
                }
                else
                {
                    var midPts = new List<Point3>(chain.Count);
                    for (int i = 0; i < chain.Count; i++)
                    {
                        RailNode nd = chain[i];
                        double zTop = nd.BasePt.Z + nd.RailHeight - ctx.TopRailH;
                        double zBot = nd.BasePt.Z + zStart;
                        double zMid = zBot + frac * Math.Max(40.0, zTop - zBot);
                        midPts.Add(new Point3(nd.BasePt.X + nd.OutNormal.X * latShift, nd.BasePt.Y + nd.OutNormal.Y * latShift, zMid));
                    }
                    EmitRailChain(ctx, midPts, ctx.MidProf, ctx.MidMat, ctx.MidCls, ctx.MidName, ctx.MidPre, ctx.MidNo,
                        p.RailingMidRotation, BeamRole.RailingMidRail);
                }
            }
        }

        /// <summary>
        /// Ofsetli Tutunma Kupestesi (Offset Grab Rail — EN ISO 14122-3 / ADA) + her dikmede L-dirsek.
        /// </summary>
        public static void EmitOffsetGrabRail(RailRunContext ctx, List<RailNode> chain, List<PostPlacement> posts)
        {
            StairParameters p = ctx.Params;
            if (!p.RailingGrabRailEnabled) return;

            double grabOff = Math.Max(25.0, p.RailingGrabRailOffset);
            double grabZOff = p.RailingGrabRailZOffset;
            string grabProf = string.IsNullOrEmpty(p.RailingGrabRailProfile) ? "D33.7*2.6" : p.RailingGrabRailProfile;
            double grabH, grabW;
            ProfileDimensionParser.Parse(grabProf, out grabH, out grabW);

            // Merdiven icine dogru (-OutNormal) ofsetli kesintisiz boru
            var grabPts = RailingPathBuilder.BuildElevatedRailPolyline(p, chain, grabZOff - grabH * 0.5, -grabOff);
            EmitRailChain(ctx, grabPts, grabProf, ctx.TopMat, ctx.TopCls, "TUTUNMA_KP", ctx.TopPre, ctx.TopNo,
                ProfileRotation.Top, BeamRole.RailingGrabRail);

            // Her dikmede tutunma dirsegi (yatay pim)
            for (int i = 0; i < posts.Count; i++)
            {
                PostPlacement pp = posts[i];
                double zBr = pp.TopPt.Z + grabZOff - grabH * 0.5;
                Point3 pPost = new Point3(pp.BasePt.X, pp.BasePt.Y, zBr);
                Point3 pGrab = new Point3(pp.BasePt.X - pp.OutNormal.X * grabOff, pp.BasePt.Y - pp.OutNormal.Y * grabOff, zBr);
                if (pPost.DistanceTo(pGrab) < 10.0) continue;

                ctx.Result.Beams.Add(new BeamSpec
                {
                    Start = pPost,
                    End = pGrab,
                    Profile = "D14",
                    Material = ctx.TopMat,
                    Name = "KP_DIRSEK",
                    PartPrefix = ctx.TopPre,
                    PartStartNumber = ctx.TopNo,
                    AssemblyPrefix = ctx.AsmPrefix,
                    AssemblyStartNumber = ctx.AsmStart,
                    Class = ctx.TopCls,
                    PlanePosition = BeamPlane.Middle,
                    DepthPosition = BeamDepth.Middle,
                    Rotation = ProfileRotation.Top,
                    Role = BeamRole.RailingBracket,
                    AssemblyGroup = ctx.AsmGroup,
                    IsGroupMainPart = false
                });
            }
        }

        /// <summary>
        /// Sadece Duvar Kupestesi (WallHandrailOnly): dikme ve dolgu olmadan duvara rozetli L-dirseklerle bagli boru.
        /// </summary>
        public static void EmitWallHandrailOnly(RailRunContext ctx, List<RailNode> chain, List<PostPlacement> bracketSpots)
        {
            StairParameters p = ctx.Params;
            double wallOff = Math.Max(35.0, p.RailingGrabRailOffset > 0 ? p.RailingGrabRailOffset : 65.0);
            var railPts = RailingPathBuilder.BuildElevatedRailPolyline(p, chain, -ctx.TopRailH * 0.5, -wallOff);
            var withEnds = ApplyEndReturnStyles(p, chain, railPts, -wallOff);

            EmitRailChain(ctx, withEnds, ctx.TopProf, ctx.TopMat, ctx.TopCls, ctx.TopName, ctx.TopPre, ctx.TopNo,
                p.RailingTopRotation, BeamRole.RailingHandrail);

            for (int i = 0; i < bracketSpots.Count; i++)
            {
                PostPlacement sp = bracketSpots[i];
                double zRail = sp.TopPt.Z - ctx.TopRailH * 0.5;
                Point3 pWall = new Point3(sp.BasePt.X, sp.BasePt.Y, zRail);
                Point3 pPipe = new Point3(sp.BasePt.X - sp.OutNormal.X * wallOff, sp.BasePt.Y - sp.OutNormal.Y * wallOff, zRail);

                ctx.Result.Beams.Add(new BeamSpec
                {
                    Start = pWall,
                    End = pPipe,
                    Profile = "D14",
                    Material = ctx.TopMat,
                    Name = "DUVAR_DIRSEK",
                    PartPrefix = ctx.TopPre,
                    PartStartNumber = ctx.TopNo,
                    AssemblyPrefix = ctx.AsmPrefix,
                    AssemblyStartNumber = ctx.AsmStart,
                    Class = ctx.TopCls,
                    PlanePosition = BeamPlane.Middle,
                    DepthPosition = BeamDepth.Middle,
                    Rotation = ProfileRotation.Top,
                    Role = BeamRole.RailingBracket,
                    AssemblyGroup = ctx.AsmGroup,
                    IsGroupMainPart = false
                });
                EmitWallFlangePlate(ctx, pWall, sp.OutNormal, "WB_" + i);
            }
        }

        private static void EmitButtBetweenPostRails(
            RailRunContext ctx, List<PostPlacement> posts, double heightAboveBase, bool fromBase, BeamRole role)
        {
            double halfPost = Math.Max(ctx.PostH, ctx.PostW) * 0.5;
            for (int i = 0; i < posts.Count - 1; i++)
            {
                PostPlacement a = posts[i];
                PostPlacement b = posts[i + 1];
                Point3 pa = new Point3(a.BasePt.X, a.BasePt.Y, fromBase ? (a.BasePt.Z + heightAboveBase) : (a.TopPt.Z - heightAboveBase));
                Point3 pb = new Point3(b.BasePt.X, b.BasePt.Y, fromBase ? (b.BasePt.Z + heightAboveBase) : (b.TopPt.Z - heightAboveBase));
                EmitTrimmedSegmentBetweenPosts(ctx, pa, pb, halfPost, role);
            }
        }

        private static void EmitButtBetweenPostFractionalRails(
            RailRunContext ctx, List<PostPlacement> posts, double zStart, double frac, BeamRole role)
        {
            double halfPost = Math.Max(ctx.PostH, ctx.PostW) * 0.5;
            for (int i = 0; i < posts.Count - 1; i++)
            {
                PostPlacement a = posts[i];
                PostPlacement b = posts[i + 1];
                double za = a.BasePt.Z + zStart + frac * Math.Max(40.0, (a.TopPt.Z - ctx.TopRailH) - (a.BasePt.Z + zStart));
                double zb = b.BasePt.Z + zStart + frac * Math.Max(40.0, (b.TopPt.Z - ctx.TopRailH) - (b.BasePt.Z + zStart));
                EmitTrimmedSegmentBetweenPosts(ctx, new Point3(a.BasePt.X, a.BasePt.Y, za), new Point3(b.BasePt.X, b.BasePt.Y, zb), halfPost, role);
            }
        }

        private static void EmitTrimmedSegmentBetweenPosts(RailRunContext ctx, Point3 pa, Point3 pb, double halfPost, BeamRole role)
        {
            double dx = pb.X - pa.X, dy = pb.Y - pa.Y, dz = pb.Z - pa.Z;
            double hLen = Math.Sqrt(dx * dx + dy * dy);
            if (hLen < halfPost * 2.0 + 15.0) return;

            double trimFrac = halfPost / hLen;
            Point3 sPt = new Point3(pa.X + dx * trimFrac, pa.Y + dy * trimFrac, pa.Z + dz * trimFrac);
            Point3 ePt = new Point3(pb.X - dx * trimFrac, pb.Y - dy * trimFrac, pb.Z - dz * trimFrac);

            Vector3 horizDir = new Vector3(dx / hLen, dy / hLen, 0);
            Vector3 sideV = new Vector3(-horizDir.Y, horizDir.X, 0);

            bool isMain = !ctx.IsMainPlaced;
            ctx.Result.Beams.Add(new BeamSpec
            {
                Start = sPt,
                End = ePt,
                Profile = ctx.MidProf,
                Material = ctx.MidMat,
                Name = ctx.MidName,
                PartPrefix = ctx.MidPre,
                PartStartNumber = ctx.MidNo,
                AssemblyPrefix = ctx.AsmPrefix,
                AssemblyStartNumber = ctx.AsmStart,
                Class = ctx.MidCls,
                PlanePosition = BeamPlane.Middle,
                DepthPosition = BeamDepth.Middle,
                Rotation = ctx.Params.RailingMidRotation,
                Role = role,
                StartFitting = new PlaneSpec { Origin = sPt, AxisX = sideV, AxisY = new Vector3(0, 0, 1) },
                EndFitting = new PlaneSpec { Origin = ePt, AxisX = sideV, AxisY = new Vector3(0, 0, 1) },
                AssemblyGroup = ctx.AsmGroup,
                IsGroupMainPart = isMain,
                ParentAssemblyGroup = isMain ? ctx.ParentGroup : null,
                ConnectAsSubAssembly = isMain && ctx.AsSubAsm
            });
            ctx.IsMainPlaced = true;
        }

        private static List<Point3> BuildConstantOffsetFromBasePolyline(List<RailNode> chain, double zFromBase, double lateralShift)
        {
            var pts = new List<Point3>(chain.Count);
            for (int i = 0; i < chain.Count; i++)
            {
                RailNode nd = chain[i];
                pts.Add(new Point3(nd.BasePt.X + nd.OutNormal.X * lateralShift, nd.BasePt.Y + nd.OutNormal.Y * lateralShift, nd.BasePt.Z + zFromBase));
            }
            return pts;
        }

        private static List<Point3> ApplyEndReturnStyles(StairParameters p, List<RailNode> chain, List<Point3> basePts, double latShift)
        {
            var pts = new List<Point3>(basePts);
            double ext = Math.Max(0.0, p.RailingEndExtension);

            if (pts.Count >= 2 && p.RailingStartEndStyle != RailingEndStyle.StraightCut)
            {
                Point3 p0 = pts[0];
                Vector3 dir0 = new Vector3(pts[1].X - p0.X, pts[1].Y - p0.Y, 0);
                dir0 = dir0.Length > 1e-6 ? dir0.Normalized() : new Vector3(1, 0, 0);

                if (p.RailingStartEndStyle == RailingEndStyle.HorizontalExtension && ext >= 1.0)
                {
                    pts.Insert(0, new Point3(p0.X - dir0.X * ext, p0.Y - dir0.Y * ext, p0.Z));
                }
                else if (p.RailingStartEndStyle == RailingEndStyle.ReturnToPost)
                {
                    double hExt = Math.Min(ext, 160.0);
                    Point3 pExt = hExt >= 1.0 ? new Point3(p0.X - dir0.X * hExt, p0.Y - dir0.Y * hExt, p0.Z) : p0;
                    Point3 pDown = new Point3(pExt.X, pExt.Y, chain[0].BasePt.Z + 120.0);
                    if (hExt >= 1.0) pts.Insert(0, pExt);
                    pts.Insert(0, pDown);
                }
                else if (p.RailingStartEndStyle == RailingEndStyle.WallReturn)
                {
                    Vector3 outN = chain[0].OutNormal;
                    pts.Insert(0, new Point3(p0.X + outN.X * 100.0, p0.Y + outN.Y * 100.0, p0.Z));
                }
                else if (p.RailingStartEndStyle == RailingEndStyle.ClosedLoopReturn)
                {
                    // Kapali U-Donus: ileri uzan -> asagi don -> son dikmeye/alt kayita geri birles
                    double hExt = Math.Max(60.0, Math.Min(ext > 1.0 ? ext : 150.0, 220.0));
                    double zLoopBot = chain[0].BasePt.Z + Math.Max(100.0, p.RailingBottomRailClearance);
                    Point3 pOut = new Point3(p0.X - dir0.X * hExt, p0.Y - dir0.Y * hExt, p0.Z);
                    Point3 pBotOut = new Point3(pOut.X, pOut.Y, zLoopBot);
                    Point3 pBotIn = new Point3(p0.X, p0.Y, zLoopBot);
                    pts.Insert(0, pOut);
                    pts.Insert(0, pBotOut);
                    pts.Insert(0, pBotIn);
                }
            }

            if (pts.Count >= 2 && p.RailingTopEndStyle != RailingEndStyle.StraightCut)
            {
                Point3 pLast = pts[pts.Count - 1];
                Point3 pPrev = pts[pts.Count - 2];
                Vector3 dirE = new Vector3(pLast.X - pPrev.X, pLast.Y - pPrev.Y, 0);
                dirE = dirE.Length > 1e-6 ? dirE.Normalized() : new Vector3(1, 0, 0);

                if (p.RailingTopEndStyle == RailingEndStyle.HorizontalExtension && ext >= 1.0)
                {
                    pts.Add(new Point3(pLast.X + dirE.X * ext, pLast.Y + dirE.Y * ext, pLast.Z));
                }
                else if (p.RailingTopEndStyle == RailingEndStyle.ReturnToPost)
                {
                    double hExt = Math.Min(ext, 160.0);
                    Point3 pExt = hExt >= 1.0 ? new Point3(pLast.X + dirE.X * hExt, pLast.Y + dirE.Y * hExt, pLast.Z) : pLast;
                    Point3 pDown = new Point3(pExt.X, pExt.Y, chain[chain.Count - 1].BasePt.Z + 120.0);
                    if (hExt >= 1.0) pts.Add(pExt);
                    pts.Add(pDown);
                }
                else if (p.RailingTopEndStyle == RailingEndStyle.WallReturn)
                {
                    Vector3 outN = chain[chain.Count - 1].OutNormal;
                    pts.Add(new Point3(pLast.X + outN.X * 100.0, pLast.Y + outN.Y * 100.0, pLast.Z));
                }
                else if (p.RailingTopEndStyle == RailingEndStyle.ClosedLoopReturn)
                {
                    double hExt = Math.Max(60.0, Math.Min(ext > 1.0 ? ext : 150.0, 220.0));
                    double zLoopBot = chain[chain.Count - 1].BasePt.Z + Math.Max(100.0, p.RailingBottomRailClearance);
                    Point3 pOut = new Point3(pLast.X + dirE.X * hExt, pLast.Y + dirE.Y * hExt, pLast.Z);
                    Point3 pBotOut = new Point3(pOut.X, pOut.Y, zLoopBot);
                    Point3 pBotIn = new Point3(pLast.X, pLast.Y, zLoopBot);
                    pts.Add(pOut);
                    pts.Add(pBotOut);
                    pts.Add(pBotIn);
                }
            }

            return pts;
        }

        public static void EmitRailChain(
            RailRunContext ctx, List<Point3> pts,
            string prof, string mat, string cls, string name, string partPre, int partNo,
            ProfileRotation rot, BeamRole role)
        {
            if (pts.Count < 2) return;

            if (ctx.Params.RailingCornerType == RailingCornerType.BentPolyBeam)
            {
                double bendR = Math.Max(0.0, ctx.Params.RailingBendRadius);
                bool isMain = !ctx.IsMainPlaced;
                var pb = new PolyBeamSpec
                {
                    Profile = prof,
                    Material = mat,
                    Name = name,
                    PartPrefix = partPre,
                    PartStartNumber = partNo,
                    AssemblyPrefix = ctx.AsmPrefix,
                    AssemblyStartNumber = ctx.AsmStart,
                    Class = cls,
                    PlanePosition = BeamPlane.Middle,
                    DepthPosition = BeamDepth.Middle,
                    Rotation = rot,
                    AssemblyGroup = ctx.AsmGroup,
                    IsGroupMainPart = isMain,
                    ParentAssemblyGroup = isMain ? ctx.ParentGroup : null,
                    ConnectAsSubAssembly = isMain && ctx.AsSubAsm
                };
                for (int i = 0; i < pts.Count; i++)
                {
                    double r = (i > 0 && i < pts.Count - 1) ? bendR : 0.0;
                    pb.Points.Add(new PolyBeamPointSpec(pts[i], r));
                }
                ctx.Result.PolyBeams.Add(pb);
                ctx.IsMainPlaced = true;
                return;
            }

            // 3B Gonyeli Birlesim (Miter3D)
            int segCount = pts.Count - 1;
            var jointPlanes = new PlaneSpec[pts.Count];
            for (int k = 1; k < pts.Count - 1; k++)
            {
                Vector3 u1 = (pts[k - 1] - pts[k]).Normalized();
                Vector3 u2 = (pts[k + 1] - pts[k]).Normalized();
                Vector3 bis = u1 + u2;
                Vector3 perp = Vector3.Cross(u1, u2);
                if (perp.Length > 1e-5 && bis.Length > 1e-5)
                    jointPlanes[k] = new PlaneSpec { Origin = pts[k], AxisX = bis.Normalized(), AxisY = perp.Normalized() };
            }

            const double ext = 60.0;
            for (int i = 0; i < segCount; i++)
            {
                Point3 a = pts[i];
                Point3 b = pts[i + 1];
                Vector3 dir = (b - a).Normalized();
                if (dir.Length < 1e-6) continue;

                Point3 pStart = (i > 0 && jointPlanes[i] != null) ? (a + dir * (-ext)) : a;
                Point3 pEnd = (i < segCount - 1 && jointPlanes[i + 1] != null) ? (b + dir * ext) : b;

                bool isMain = !ctx.IsMainPlaced;
                ctx.Result.Beams.Add(new BeamSpec
                {
                    Start = pStart,
                    End = pEnd,
                    Profile = prof,
                    Material = mat,
                    Name = name,
                    PartPrefix = partPre,
                    PartStartNumber = partNo,
                    AssemblyPrefix = ctx.AsmPrefix,
                    AssemblyStartNumber = ctx.AsmStart,
                    Class = cls,
                    PlanePosition = BeamPlane.Middle,
                    DepthPosition = BeamDepth.Middle,
                    Rotation = rot,
                    Role = role,
                    StartFitting = (i > 0) ? jointPlanes[i] : null,
                    EndFitting = (i < segCount - 1) ? jointPlanes[i + 1] : null,
                    AssemblyGroup = ctx.AsmGroup,
                    IsGroupMainPart = isMain,
                    ParentAssemblyGroup = isMain ? ctx.ParentGroup : null,
                    ConnectAsSubAssembly = isMain && ctx.AsSubAsm
                });
                ctx.IsMainPlaced = true;
            }
        }

        private static void EmitWallFlangePlate(RailRunContext ctx, Point3 center, Vector3 normal, string tagSuffix)
        {
            StairParameters p = ctx.Params;
            double thk = p.RailingMountPlateThickness > 0 ? p.RailingMountPlateThickness : 8.0;
            Vector3 n = (normal.Length > 1e-6) ? normal.Normalized() : new Vector3(0, 1, 0);
            Vector3 t = new Vector3(-n.Y, n.X, 0);
            double h = 45.0;
            ctx.Result.Plates.Add(new ContourPlateSpec
            {
                Points = new List<Point3>
                {
                    new Point3(center.X - t.X * h, center.Y - t.Y * h, center.Z - h),
                    new Point3(center.X + t.X * h, center.Y + t.Y * h, center.Z - h),
                    new Point3(center.X + t.X * h, center.Y + t.Y * h, center.Z + h),
                    new Point3(center.X - t.X * h, center.Y - t.Y * h, center.Z + h)
                },
                Thickness = thk,
                Material = string.IsNullOrEmpty(p.RailingMountPlateMaterial) ? "S235JR" : p.RailingMountPlateMaterial,
                Name = "DUVAR_FLANS",
                PartPrefix = "DF",
                PartStartNumber = 1,
                AssemblyPrefix = ctx.AsmPrefix,
                AssemblyStartNumber = ctx.AsmStart,
                Class = string.IsNullOrEmpty(p.RailingMountPlateClass) ? "3" : p.RailingMountPlateClass,
                DepthPosition = BeamDepth.Middle,
                AssemblyGroup = ctx.AsmGroup,
                IsGroupMainPart = false,
                PartTag = "RL_WALL_" + ctx.SideKey + "_" + tagSuffix
            });
        }

        private static void EmitEndCapPlate(RailRunContext ctx, Point3 center, Vector3 axis, double profH, double profW, string tagSuffix)
        {
            if (axis.Length < 1e-6) return;
            Vector3 n = axis.Normalized();
            Vector3 up = Math.Abs(n.Z) < 0.9 ? new Vector3(0, 0, 1) : new Vector3(1, 0, 0);
            Vector3 u = Vector3.Cross(n, up).Normalized();
            Vector3 v = Vector3.Cross(u, n).Normalized();
            double hw = Math.Max(15.0, profW * 0.5);
            double hh = Math.Max(15.0, profH * 0.5);

            ctx.Result.Plates.Add(new ContourPlateSpec
            {
                Points = new List<Point3>
                {
                    new Point3(center.X - u.X * hw - v.X * hh, center.Y - u.Y * hw - v.Y * hh, center.Z - u.Z * hw - v.Z * hh),
                    new Point3(center.X + u.X * hw - v.X * hh, center.Y + u.Y * hw - v.Y * hh, center.Z + u.Z * hw - v.Z * hh),
                    new Point3(center.X + u.X * hw + v.X * hh, center.Y + u.Y * hw + v.Y * hh, center.Z + u.Z * hw + v.Z * hh),
                    new Point3(center.X - u.X * hw + v.X * hh, center.Y - u.Y * hw + v.Y * hh, center.Z - u.Z * hw + v.Z * hh)
                },
                Thickness = 4.0,
                Material = ctx.TopMat,
                Name = "UC_TAPA",
                PartPrefix = "TP",
                PartStartNumber = 1,
                AssemblyPrefix = ctx.AsmPrefix,
                AssemblyStartNumber = ctx.AsmStart,
                Class = ctx.TopCls,
                DepthPosition = BeamDepth.Middle,
                AssemblyGroup = ctx.AsmGroup,
                IsGroupMainPart = false,
                PartTag = "RL_CAP_" + ctx.SideKey + "_" + tagSuffix
            });
        }
    }
}
