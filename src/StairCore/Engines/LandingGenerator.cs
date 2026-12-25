using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines
{
    /// <summary>
    /// Ara sahanlik (90° / 180°) ve Ust Sahanlik (son basamak ustu) ureticisi.
    /// Ara sahanlik ve ust sahanlik tamamen bagimsiz profil/malzeme/sinif/ad/poz/sac parametreleri kullanir.
    /// </summary>
    public static class LandingGenerator
    {
        private class LandingConfig
        {
            public CornerJointType CornerType;
            public string FrameProfile, FrameMaterial, FrameClass, FrameName, PartPrefix, AsmPrefix;
            public ProfileRotation FrameRotation;
            public int PartStart, AsmStart;

            public string StiffProfile, StiffMaterial, StiffClass, StiffName, StiffPartPrefix;
            public ProfileRotation StiffRotation;
            public int StiffPartStart, StiffCount;
            public StiffenerDirection StiffDir;

            public bool PlateEnabled;
            public double PlateThickness, PlateEdgeGap;
            public string PlateMaterial, PlateClass, PlateName, PlatePartPrefix;
            public int PlatePartStart;
        }

        public static void Generate(StairParameters p, StairLayoutPlan plan, StairGeometryResult res)
        {
            if (plan.Landing != null)
            {
                var mid = new LandingConfig
                {
                    CornerType = p.LandingCornerType,
                    FrameProfile = p.LandingFrameProfile,
                    FrameMaterial = p.LandingMaterial,
                    FrameRotation = p.LandingFrameRotation,
                    FrameClass = p.LandingClass,
                    FrameName = p.LandingName,
                    PartPrefix = p.LandingPartPrefix,
                    PartStart = p.LandingPartStart,
                    AsmPrefix = p.LandingAsmPrefix,
                    AsmStart = p.LandingAsmStart,
                    StiffProfile = p.LandingStiffProfile,
                    StiffMaterial = p.LandingStiffMaterial,
                    StiffRotation = p.LandingStiffRotation,
                    StiffClass = p.LandingStiffClass,
                    StiffName = p.LandingStiffName,
                    StiffPartPrefix = p.LandingStiffPartPrefix,
                    StiffPartStart = p.LandingStiffPartStart,
                    StiffCount = p.LandingStiffCount,
                    StiffDir = p.LandingStiffDir,
                    PlateEnabled = p.LandingPlateEnabled,
                    PlateThickness = p.LandingPlateThickness,
                    PlateEdgeGap = p.LandingPlateEdgeGap,
                    PlateMaterial = p.LandingPlateMaterial,
                    PlateClass = p.LandingPlateClass,
                    PlateName = p.LandingPlateName,
                    PlatePartPrefix = p.LandingPlatePartPrefix,
                    PlatePartStart = p.LandingPlatePartStart
                };
                GenerateSingleLanding(p, mid, plan.Landing, "LANDING", -100, res);
            }

            if (plan.TopLanding != null)
            {
                var top = new LandingConfig
                {
                    CornerType = p.TopLandingCornerType,
                    FrameProfile = p.TopLandingFrameProfile,
                    FrameMaterial = p.TopLandingMaterial,
                    FrameRotation = p.TopLandingFrameRotation,
                    FrameClass = p.TopLandingClass,
                    FrameName = p.TopLandingName,
                    PartPrefix = p.TopLandingPartPrefix,
                    PartStart = p.TopLandingPartStart,
                    AsmPrefix = p.TopLandingAsmPrefix,
                    AsmStart = p.TopLandingAsmStart,
                    StiffProfile = p.TopLandingStiffProfile,
                    StiffMaterial = p.TopLandingStiffMaterial,
                    StiffRotation = p.TopLandingStiffRotation,
                    StiffClass = p.TopLandingStiffClass,
                    StiffName = p.TopLandingStiffName,
                    StiffPartPrefix = p.TopLandingStiffPartPrefix,
                    StiffPartStart = p.TopLandingStiffPartStart,
                    StiffCount = p.TopLandingStiffCount,
                    StiffDir = p.TopLandingStiffDir,
                    PlateEnabled = p.TopLandingPlateEnabled,
                    PlateThickness = p.TopLandingPlateThickness,
                    PlateEdgeGap = p.TopLandingPlateEdgeGap,
                    PlateMaterial = p.TopLandingPlateMaterial,
                    PlateClass = p.TopLandingPlateClass,
                    PlateName = p.TopLandingPlateName,
                    PlatePartPrefix = p.TopLandingPlatePartPrefix,
                    PlatePartStart = p.TopLandingPlatePartStart
                };
                GenerateSingleLanding(p, top, plan.TopLanding, "TOP_LANDING", -200, res);
            }
        }

        private static void GenerateSingleLanding(
            StairParameters p, LandingConfig cfg, LandingSegment land, string groupId, int landingIndex, StairGeometryResult res)
        {
            double spanX = land.MaxX - land.MinX;
            double spanY = land.MaxY - land.MinY;
            if (spanX < 5.0 || spanY < 5.0) return;

            string frameProf = string.IsNullOrEmpty(cfg.FrameProfile) ? p.TreadFrameProfile : cfg.FrameProfile;
            string frameMat = string.IsNullOrEmpty(cfg.FrameMaterial) ? p.TreadMaterial : cfg.FrameMaterial;
            string frameCls = string.IsNullOrEmpty(cfg.FrameClass) ? p.TreadClass : cfg.FrameClass;
            string frameName = string.IsNullOrEmpty(cfg.FrameName) ? "SAHANLIK" : cfg.FrameName;
            string partPre = string.IsNullOrEmpty(cfg.PartPrefix) ? "P" : cfg.PartPrefix;
            int partNo = cfg.PartStart > 0 ? cfg.PartStart : 1;
            string asmPre = string.IsNullOrEmpty(cfg.AsmPrefix) ? "HOP" : cfg.AsmPrefix;
            int asmNo = cfg.AsmStart > 0 ? cfg.AsmStart : 1;

            string stiffProf = string.IsNullOrEmpty(cfg.StiffProfile) ? p.TreadStiffenerProfile : cfg.StiffProfile;
            string stiffMat = string.IsNullOrEmpty(cfg.StiffMaterial) ? frameMat : cfg.StiffMaterial;
            string stiffCls = string.IsNullOrEmpty(cfg.StiffClass) ? frameCls : cfg.StiffClass;
            string stiffName = string.IsNullOrEmpty(cfg.StiffName) ? "SH_KAYIT" : cfg.StiffName;
            string stiffPre = string.IsNullOrEmpty(cfg.StiffPartPrefix) ? "P" : cfg.StiffPartPrefix;
            int stiffNo = cfg.StiffPartStart > 0 ? cfg.StiffPartStart : 1;

            bool miter = (cfg.CornerType == CornerJointType.Miter45);
            double coverThk = (cfg.PlateEnabled && cfg.PlateThickness > 0) ? cfg.PlateThickness : 0.0;
            double coverGap = Math.Max(0.0, cfg.PlateEdgeGap);
            double zFinished = land.Elevation;
            double zFrameTop = zFinished - coverThk;

            Point3 cFM = new Point3(land.MinX, land.MinY, zFrameTop);
            Point3 cFP = new Point3(land.MinX, land.MaxY, zFrameTop);
            Point3 cBP = new Point3(land.MaxX, land.MaxY, zFrameTop);
            Point3 cBM = new Point3(land.MaxX, land.MinY, zFrameTop);

            string asmParent; bool asmSub, asmSite;
            FramedTreadGenerator.ResolveParentLink(p.TreadAssemblyMode, out asmParent, out asmSub, out asmSite);

            var bFront = FramedTreadGenerator.Make(
                cFM, cFP,
                frameProf, frameMat, partPre, partNo, asmPre, asmNo, frameName, frameCls,
                BeamPlane.Right, BeamDepth.Behind, cfg.FrameRotation,
                BeamRole.LandingFront, landingIndex, 0, new Vector3(1, 0, 0),
                groupId, isMain: true, parentGroup: asmParent, asSubAssembly: asmSub, asSiteWeld: asmSite);

            var bBack = FramedTreadGenerator.Make(
                cBM, cBP,
                frameProf, frameMat, partPre, partNo, asmPre, asmNo, frameName, frameCls,
                BeamPlane.Left, BeamDepth.Behind, cfg.FrameRotation,
                BeamRole.LandingBack, landingIndex, 0, new Vector3(1, 0, 0),
                groupId, isMain: false, parentGroup: null, asSubAssembly: false);

            var bLeft = FramedTreadGenerator.Make(
                cFP, cBP,
                frameProf, frameMat, partPre, partNo, asmPre, asmNo, frameName, frameCls,
                BeamPlane.Right, BeamDepth.Behind, cfg.FrameRotation,
                BeamRole.LandingLeft, landingIndex, 0, new Vector3(1, 0, 0),
                groupId, isMain: false, parentGroup: null, asSubAssembly: false);

            var bRight = FramedTreadGenerator.Make(
                cFM, cBM,
                frameProf, frameMat, partPre, partNo, asmPre, asmNo, frameName, frameCls,
                BeamPlane.Left, BeamDepth.Behind, cfg.FrameRotation,
                BeamRole.LandingRight, landingIndex, 0, new Vector3(1, 0, 0),
                groupId, isMain: false, parentGroup: null, asSubAssembly: false);

            if (miter)
            {
                FramedTreadGenerator.ApplyRectMiterFittings(
                    bFront, bBack, bLeft, bRight,
                    cFM, cFP, cBP, cBM,
                    new Vector3(1, 0, 0), new Vector3(0, 1, 0));
            }

            bFront.PartTag = "LND_F_" + groupId; bBack.PartTag = "LND_B_" + groupId;
            bLeft.PartTag = "LND_L_" + groupId; bRight.PartTag = "LND_R_" + groupId;
            res.Beams.Add(bFront);
            res.Beams.Add(bBack);
            res.Beams.Add(bLeft);
            res.Beams.Add(bRight);

            int nStiff = cfg.StiffCount;
            if (nStiff > 0)
            {
                if (cfg.StiffDir == StiffenerDirection.VerticalY)
                {
                    for (int k = 1; k <= nStiff; k++)
                    {
                        double x = land.MinX + k * spanX / (nStiff + 1);
                        res.Beams.Add(FramedTreadGenerator.Make(
                            new Point3(x, land.MinY, zFrameTop),
                            new Point3(x, land.MaxY, zFrameTop),
                            stiffProf, stiffMat, stiffPre, stiffNo, asmPre, asmNo, stiffName, stiffCls,
                            BeamPlane.Middle, BeamDepth.Behind, cfg.StiffRotation,
                            BeamRole.LandingStiffener, landingIndex, 0, new Vector3(0, 1, 0),
                            groupId, isMain: false, parentGroup: null, asSubAssembly: false));
                    }
                }
                else
                {
                    for (int k = 1; k <= nStiff; k++)
                    {
                        double y = land.MinY + k * spanY / (nStiff + 1);
                        res.Beams.Add(FramedTreadGenerator.Make(
                            new Point3(land.MinX, y, zFrameTop),
                            new Point3(land.MaxX, y, zFrameTop),
                            stiffProf, stiffMat, stiffPre, stiffNo, asmPre, asmNo, stiffName, stiffCls,
                            BeamPlane.Middle, BeamDepth.Behind, cfg.StiffRotation,
                            BeamRole.LandingStiffener, landingIndex, 0, new Vector3(1, 0, 0),
                            groupId, isMain: false, parentGroup: null, asSubAssembly: false));
                    }
                }
            }

            if (coverThk > 0)
            {
                double x0 = land.MinX + coverGap;
                double x1 = land.MaxX - coverGap;
                double y0 = land.MinY + coverGap;
                double y1 = land.MaxY - coverGap;
                if (x1 > x0 + 2.0 && y1 > y0 + 2.0)
                {
                    string plMat = string.IsNullOrEmpty(cfg.PlateMaterial) ? frameMat : cfg.PlateMaterial;
                    string plCls = string.IsNullOrEmpty(cfg.PlateClass) ? frameCls : cfg.PlateClass;
                    string plName = string.IsNullOrEmpty(cfg.PlateName) ? frameName + "_SAC" : cfg.PlateName;
                    string plPre = string.IsNullOrEmpty(cfg.PlatePartPrefix) ? partPre : cfg.PlatePartPrefix;
                    int plNo = cfg.PlatePartStart > 0 ? cfg.PlatePartStart : partNo;

                    res.Plates.Add(new ContourPlateSpec
                    {
                        Points = new List<Point3>
                        {
                            new Point3(x0, y0, zFinished),
                            new Point3(x1, y0, zFinished),
                            new Point3(x1, y1, zFinished),
                            new Point3(x0, y1, zFinished)
                        },
                        Thickness = coverThk,
                        Material = plMat,
                        Name = plName,
                        PartPrefix = plPre,
                        PartStartNumber = plNo,
                        AssemblyPrefix = asmPre,
                        AssemblyStartNumber = asmNo,
                        Class = plCls,
                        DepthPosition = BeamDepth.Behind,
                        AssemblyGroup = groupId,
                        IsGroupMainPart = false,
                        PartTag = "CVR_" + groupId
                    });
                }
            }
        }
    }
}
