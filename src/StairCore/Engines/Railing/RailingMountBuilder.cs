using System;
using System.Collections.Generic;
using System.Globalization;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines.Railing
{
    /// <summary>
    /// Tekli veya Cift Lama (TwinFlatBar) dikmeleri ve 7 gercek sase/basamak baglanti detayini uretir.
    /// Yandan civatali plaka/kosebent baglantilarinda en yakin gercek limon saci / kirisi / basamak yan
    /// cercevesini bularak Tekla civatalarinin her iki parcayi birlikte delmesini saglar.
    /// </summary>
    internal static class RailingMountBuilder
    {
        public static void EmitStanchionsAndMounts(RailRunContext ctx, List<PostPlacement> posts)
        {
            StairParameters p = ctx.Params;
            StairGeometryResult res = ctx.Result;

            double mpThk = p.RailingMountPlateThickness > 0 ? p.RailingMountPlateThickness : 10.0;
            double mpW = p.RailingMountPlateWidth > 0 ? p.RailingMountPlateWidth : 100.0;
            double mpL = p.RailingMountPlateLength > 0 ? p.RailingMountPlateLength : 160.0;
            string mpMat = string.IsNullOrEmpty(p.RailingMountPlateMaterial) ? ctx.PostMat : p.RailingMountPlateMaterial;
            string mpCls = string.IsNullOrEmpty(p.RailingMountPlateClass) ? "3" : p.RailingMountPlateClass;
            string mpName = string.IsNullOrEmpty(p.RailingMountPlateName) ? "KORK_PL" : p.RailingMountPlateName;
            string mpPre = string.IsNullOrEmpty(p.RailingMountPlatePartPrefix) ? "KPL" : p.RailingMountPlatePartPrefix;
            int mpNo = p.RailingMountPlatePartStart > 0 ? p.RailingMountPlatePartStart : 1;

            double drop = Math.Max(0.0, p.RailingPostDrop);
            bool isTwin = (p.RailingPostStyle == RailingPostStyle.TwinFlatBar);
            double twinGap = Math.Max(4.0, p.RailingTwinGap);
            double postLeafThk = Math.Min(ctx.PostH, ctx.PostW);
            double twinHalfShift = twinGap * 0.5 + postLeafThk * 0.5;

            for (int i = 0; i < posts.Count; i++)
            {
                PostPlacement pp = posts[i];
                RailingMountType mount = pp.IsLanding ? ctx.LandingMount : ctx.FlightMount;
                bool isSideMount = RailingHelpers.IsSideMount(mount);

                double zTopCut = pp.TopPt.Z - ctx.TopRailH * 0.5;
                double topEdgeLift = RailingHelpers.GetStraightPlateTopLift(p, mount, pp.IsLanding, pp.Slope);

                double zBotCut;
                if (isSideMount)
                    zBotCut = pp.BasePt.Z - drop;
                else if (mount == RailingMountType.TopBasePlate)
                    zBotCut = pp.BasePt.Z + topEdgeLift + mpThk;
                else
                    zBotCut = pp.BasePt.Z + topEdgeLift;

                if (zTopCut - zBotCut < 80.0) continue;

                Vector3 horizT = new Vector3(pp.TangentDir.X, pp.TangentDir.Y, 0);
                if (horizT.Length < 1e-6) horizT = new Vector3(1, 0, 0);
                else horizT = horizT.Normalized();
                Vector3 sideV = new Vector3(-horizT.Y, horizT.X, 0);

                PlaneSpec startFit = (!isSideMount && !pp.IsLanding && p.StringerType == StringerType.PlateStraight)
                    ? new PlaneSpec { Origin = new Point3(pp.BasePt.X, pp.BasePt.Y, zBotCut), AxisX = pp.TangentDir, AxisY = sideV }
                    : new PlaneSpec { Origin = new Point3(pp.BasePt.X, pp.BasePt.Y, zBotCut), AxisX = new Vector3(1, 0, 0), AxisY = new Vector3(0, 1, 0) };

                PlaneSpec endFit = new PlaneSpec
                {
                    Origin = new Point3(pp.TopPt.X, pp.TopPt.Y, zTopCut),
                    AxisX = pp.TangentDir,
                    AxisY = sideV
                };

                string postTag = "RL_POST_" + ctx.SideKey + "_" + i;

                if (!isTwin)
                {
                    EmitSinglePostBeam(ctx, pp.BasePt.X, pp.BasePt.Y, zBotCut, zTopCut, startFit, endFit, postTag);
                }
                else
                {
                    // Cift Lama Dikme (2 paralel lama + ust/orta/alt ara takoz)
                    double ox = pp.OutNormal.X * twinHalfShift;
                    double oy = pp.OutNormal.Y * twinHalfShift;
                    EmitSinglePostBeam(ctx, pp.BasePt.X - ox, pp.BasePt.Y - oy, zBotCut, zTopCut, startFit, endFit, postTag + "_A");
                    EmitSinglePostBeam(ctx, pp.BasePt.X + ox, pp.BasePt.Y + oy, zBotCut, zTopCut, startFit, endFit, postTag + "_B");

                    // 3 kaynakli ara takoz (alt, orta, ust)
                    double[] zSpacers = new[] { zBotCut + 60.0, 0.5 * (zBotCut + zTopCut), zTopCut - 60.0 };
                    for (int sIdx = 0; sIdx < zSpacers.Length; sIdx++)
                    {
                        double zs = zSpacers[sIdx];
                        if (zs <= zBotCut + 15.0 || zs >= zTopCut - 15.0) continue;
                        res.Beams.Add(new BeamSpec
                        {
                            Start = new Point3(pp.BasePt.X - pp.OutNormal.X * (twinGap * 0.5), pp.BasePt.Y - pp.OutNormal.Y * (twinGap * 0.5), zs),
                            End = new Point3(pp.BasePt.X + pp.OutNormal.X * (twinGap * 0.5), pp.BasePt.Y + pp.OutNormal.Y * (twinGap * 0.5), zs),
                            Profile = "PL10*40",
                            Material = ctx.PostMat,
                            Name = ctx.PostName + "_TKZ",
                            PartPrefix = ctx.PostPre,
                            PartStartNumber = ctx.PostNo,
                            AssemblyPrefix = ctx.AsmPrefix,
                            AssemblyStartNumber = ctx.AsmStart,
                            Class = ctx.PostCls,
                            PlanePosition = BeamPlane.Middle,
                            DepthPosition = BeamDepth.Middle,
                            Rotation = ProfileRotation.Top,
                            Role = BeamRole.RailingBracket,
                            AssemblyGroup = ctx.AsmGroup,
                            IsGroupMainPart = false
                        });
                    }
                }

                // Dikme baglanti detayi (plaka / rozet / kosebent / takoz / gercek limon delikli civata)
                string pltTag = "RL_MNT_" + ctx.SideKey + "_" + i;
                if (mount == RailingMountType.TopBasePlate)
                {
                    double hl = mpL / 2.0, hw = mpW / 2.0;
                    res.Plates.Add(new ContourPlateSpec
                    {
                        Points = new List<Point3>
                        {
                            new Point3(pp.BasePt.X - horizT.X * hl - sideV.X * hw, pp.BasePt.Y - horizT.Y * hl - sideV.Y * hw, zBotCut),
                            new Point3(pp.BasePt.X + horizT.X * hl - sideV.X * hw, pp.BasePt.Y + horizT.Y * hl - sideV.Y * hw, zBotCut),
                            new Point3(pp.BasePt.X + horizT.X * hl + sideV.X * hw, pp.BasePt.Y + horizT.Y * hl + sideV.Y * hw, zBotCut),
                            new Point3(pp.BasePt.X - horizT.X * hl + sideV.X * hw, pp.BasePt.Y - horizT.Y * hl + sideV.Y * hw, zBotCut)
                        },
                        Thickness = mpThk,
                        Material = mpMat,
                        Name = mpName,
                        PartPrefix = mpPre,
                        PartStartNumber = mpNo,
                        AssemblyPrefix = ctx.AsmPrefix,
                        AssemblyStartNumber = ctx.AsmStart,
                        Class = mpCls,
                        DepthPosition = BeamDepth.Behind,
                        AssemblyGroup = ctx.AsmGroup,
                        IsGroupMainPart = false,
                        PartTag = pltTag
                    });

                    // Opsiyonel rozet / kapak plakasi (escutcheon cover)
                    if (p.RailingTopBaseCover)
                    {
                        double chL = hl + 8.0, chW = hw + 8.0;
                        double zCov = zBotCut + 3.0;
                        res.Plates.Add(new ContourPlateSpec
                        {
                            Points = new List<Point3>
                            {
                                new Point3(pp.BasePt.X - horizT.X * chL - sideV.X * chW, pp.BasePt.Y - horizT.Y * chL - sideV.Y * chW, zCov),
                                new Point3(pp.BasePt.X + horizT.X * chL - sideV.X * chW, pp.BasePt.Y + horizT.Y * chL - sideV.Y * chW, zCov),
                                new Point3(pp.BasePt.X + horizT.X * chL + sideV.X * chW, pp.BasePt.Y + horizT.Y * chL + sideV.Y * chW, zCov),
                                new Point3(pp.BasePt.X - horizT.X * chL + sideV.X * chW, pp.BasePt.Y - horizT.Y * chL + sideV.Y * chW, zCov)
                            },
                            Thickness = 3.0,
                            Material = mpMat,
                            Name = mpName + "_ROZET",
                            PartPrefix = mpPre,
                            PartStartNumber = mpNo,
                            AssemblyPrefix = ctx.AsmPrefix,
                            AssemblyStartNumber = ctx.AsmStart,
                            Class = mpCls,
                            DepthPosition = BeamDepth.Front,
                            AssemblyGroup = ctx.AsmGroup,
                            IsGroupMainPart = false
                        });
                    }

                    string hostTag = RailingHelpers.FindNearestHostTag(res, new Point3(pp.BasePt.X, pp.BasePt.Y, zBotCut - mpThk), 120.0);
                    RailingHelpers.EmitRailingBolts(
                        p,
                        new Point3(pp.BasePt.X, pp.BasePt.Y, zBotCut),
                        new Point3(pp.BasePt.X + horizT.X * 100.0, pp.BasePt.Y + horizT.Y * 100.0, zBotCut),
                        ProfileRotation.Top,
                        pltTag, hostTag ?? pltTag, mpThk + 35.0, res);
                }
                else if (isSideMount)
                {
                    double insetToWeb = Math.Max(0.0, p.RailingSideOffset - mpThk / 2.0);
                    double px = pp.BasePt.X - pp.OutNormal.X * insetToWeb;
                    double py = pp.BasePt.Y - pp.OutNormal.Y * insetToWeb;
                    double pz = pp.BasePt.Z - drop * 0.55;
                    double hw = mpW / 2.0;
                    double hh = mpL / 2.0;

                    if (mount == RailingMountType.SideBracketAngle)
                    {
                        // Yandan Kosebent Konsol (SideBracketAngle): limon yanina kaynakli L-konsol + civata
                        double angLen = Math.Max(80.0, mpL);
                        res.Beams.Add(new BeamSpec
                        {
                            Start = new Point3(px, py, pz - angLen * 0.5),
                            End = new Point3(px, py, pz + angLen * 0.5),
                            Profile = string.IsNullOrEmpty(p.ClipAngleProfile) ? "L80*80*8" : p.ClipAngleProfile,
                            Material = mpMat,
                            Name = mpName + "_KS",
                            PartPrefix = mpPre,
                            PartStartNumber = mpNo,
                            AssemblyPrefix = ctx.AsmPrefix,
                            AssemblyStartNumber = ctx.AsmStart,
                            Class = mpCls,
                            PlanePosition = BeamPlane.Middle,
                            DepthPosition = BeamDepth.Middle,
                            Rotation = ProfileRotation.Top,
                            Role = BeamRole.RailingBracket,
                            AssemblyGroup = ctx.AsmGroup,
                            IsGroupMainPart = false,
                            PartTag = pltTag
                        });
                    }
                    else
                    {
                        // Dusey yan baglanti plakasi (limon/basamak dis yuzune yasli)
                        res.Plates.Add(new ContourPlateSpec
                        {
                            Points = new List<Point3>
                            {
                                new Point3(px - horizT.X * hw, py - horizT.Y * hw, pz - hh),
                                new Point3(px + horizT.X * hw, py + horizT.Y * hw, pz - hh),
                                new Point3(px + horizT.X * hw, py + horizT.Y * hw, pz + hh),
                                new Point3(px - horizT.X * hw, py - horizT.Y * hw, pz + hh)
                            },
                            Thickness = mpThk,
                            Material = mpMat,
                            Name = mpName,
                            PartPrefix = mpPre,
                            PartStartNumber = mpNo,
                            AssemblyPrefix = ctx.AsmPrefix,
                            AssemblyStartNumber = ctx.AsmStart,
                            Class = mpCls,
                            DepthPosition = BeamDepth.Middle,
                            AssemblyGroup = ctx.AsmGroup,
                            IsGroupMainPart = false,
                            PartTag = pltTag
                        });

                        // Yandan Ara Takoz (Standoff Bracket): dikme ile yan plaka arasina cift yatay bayrak
                        if (mount == RailingMountType.SideStandoffBracket && insetToWeb > 8.0)
                        {
                            double[] zBr = new[] { pz - hh * 0.45, pz + hh * 0.45 };
                            for (int bIdx = 0; bIdx < zBr.Length; bIdx++)
                            {
                                res.Beams.Add(new BeamSpec
                                {
                                    Start = new Point3(px, py, zBr[bIdx]),
                                    End = new Point3(pp.BasePt.X, pp.BasePt.Y, zBr[bIdx]),
                                    Profile = "PL" + mpThk.ToString("0.##", CultureInfo.InvariantCulture) + "*50",
                                    Material = mpMat,
                                    Name = mpName + "_T",
                                    PartPrefix = mpPre,
                                    PartStartNumber = mpNo,
                                    AssemblyPrefix = ctx.AsmPrefix,
                                    AssemblyStartNumber = ctx.AsmStart,
                                    Class = mpCls,
                                    PlanePosition = BeamPlane.Middle,
                                    DepthPosition = BeamDepth.Middle,
                                    Rotation = ProfileRotation.Top,
                                    Role = BeamRole.RailingBracket,
                                    AssemblyGroup = ctx.AsmGroup,
                                    IsGroupMainPart = false
                                });
                            }
                        }
                    }

                    // Gercek limon/basamak parcasini bul -> Tekla civatalari hem plakayi hem limonu deler!
                    string hostTag = RailingHelpers.FindNearestHostTag(res, new Point3(px, py, pz), 160.0);
                    RailingHelpers.EmitRailingBolts(
                        p,
                        new Point3(px, py, pz),
                        new Point3(px + horizT.X * 100.0, py + horizT.Y * 100.0, pz),
                        ProfileRotation.Front,
                        pltTag, hostTag ?? pltTag, mpThk + 45.0, res);
                }
            }
        }

        private static void EmitSinglePostBeam(
            RailRunContext ctx, double x, double y, double zBotCut, double zTopCut,
            PlaneSpec startFit, PlaneSpec endFit, string postTag)
        {
            bool isMain = !ctx.IsMainPlaced;
            ctx.Result.Beams.Add(new BeamSpec
            {
                Start = new Point3(x, y, zBotCut - 40.0),
                End = new Point3(x, y, zTopCut + 40.0),
                Profile = ctx.PostProf,
                Material = ctx.PostMat,
                Name = ctx.PostName,
                PartPrefix = ctx.PostPre,
                PartStartNumber = ctx.PostNo,
                AssemblyPrefix = ctx.AsmPrefix,
                AssemblyStartNumber = ctx.AsmStart,
                Class = ctx.PostCls,
                PlanePosition = BeamPlane.Middle,
                DepthPosition = BeamDepth.Middle,
                Rotation = ctx.Params.RailingPostRotation,
                Role = BeamRole.RailingPost,
                StartFitting = startFit,
                EndFitting = endFit,
                AssemblyGroup = ctx.AsmGroup,
                IsGroupMainPart = isMain,
                ParentAssemblyGroup = isMain ? ctx.ParentGroup : null,
                ConnectAsSubAssembly = isMain && ctx.AsSubAsm,
                PartTag = postTag
            });
            ctx.IsMainPlaced = true;
        }
    }
}
