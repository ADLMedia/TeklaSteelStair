using System;
using System.Collections.Generic;
using StairCore.Engines.Railing;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines
{
    /// <summary>
    /// SteelStairPro (V2.0) Profesyonel Celik Korkuluk & Merdiven Baglanti Motoru (Facade).
    /// - Sol / Sag bagimsiz konfigurasyon (Yok / Tam Korkuluk / Sadece Duvar Kupestesi)
    /// - 4 dikme yerlesim modu + Tekli / Cift Lama dikme + 7 gercek limon/basamak delikli baglanti
    /// - 3 sahanlik yukseklik gecis modu (Egim Kesisimi / Deveboynu / Sabit)
    /// - 4 kayit-dikme birlesim stili + Ofsetli Tutunma Kupestesi + 5 uc donusu + Uc Tapalari
    /// - 6 dolgu tipi (Yatay Kayit, Parmaklik, Ikisi, Basamaga Dikilen, Hasir/Perfore Kaset, Cam + D-Klips)
    /// </summary>
    public static class RailingEngine
    {
        public static void Generate(StairParameters p, StairLayoutPlan plan, StairGeometryResult res)
        {
            if (plan.Flights.Count == 0 && plan.Winders.Count == 0) return;

            RailingSideConfig leftCfg = p.RailingLeftConfig;
            RailingSideConfig rightCfg = p.RailingRightConfig;

            // Geriye donuk uyumluluk: Left/RightConfig None ise eski RailingSide enum'indan coz
            if (leftCfg == RailingSideConfig.None && rightCfg == RailingSideConfig.None && p.RailingSide != RailingSideMode.None)
            {
                if (p.RailingSide == RailingSideMode.LeftOnly || p.RailingSide == RailingSideMode.BothSides)
                    leftCfg = RailingSideConfig.FullGuardrail;
                if (p.RailingSide == RailingSideMode.RightOnly || p.RailingSide == RailingSideMode.BothSides)
                    rightCfg = RailingSideConfig.FullGuardrail;
            }

            if (leftCfg == RailingSideConfig.None && rightCfg == RailingSideConfig.None) return;

            RailingMountType flightMount = RailingHelpers.ResolveFlightMount(p);
            RailingMountType landMount = RailingHelpers.ResolveLandingMount(p, flightMount);
            double flightH = p.RailingFlightHeight > 100.0 ? p.RailingFlightHeight : 950.0;
            double landH = p.RailingLandingHeight > 100.0 ? p.RailingLandingHeight : 1100.0;

            if (leftCfg != RailingSideConfig.None)
                BuildSide(p, plan, +1, leftCfg, flightMount, landMount, flightH, landH, "L", false, res);
            if (rightCfg != RailingSideConfig.None)
                BuildSide(p, plan, -1, rightCfg, flightMount, landMount, flightH, landH, "R", false, res);

            // Ust sahanlikta her iki taraf istendiyse, eksik kalan karsi sahanlik kenarini da uret
            if (plan.TopLanding != null && p.RailingTopLandingSides == 2)
            {
                if (leftCfg == RailingSideConfig.None)
                    BuildSide(p, plan, +1, RailingSideConfig.FullGuardrail, flightMount, landMount, flightH, landH, "L", true, res);
                if (rightCfg == RailingSideConfig.None)
                    BuildSide(p, plan, -1, RailingSideConfig.FullGuardrail, flightMount, landMount, flightH, landH, "R", true, res);
            }
        }

        private static void BuildSide(
            StairParameters p, StairLayoutPlan plan, int sideSign, RailingSideConfig sideCfg,
            RailingMountType flightMount, RailingMountType landMount,
            double flightH, double landH, string sideKey, bool topLandingOnly, StairGeometryResult res)
        {
            double latDist = (sideCfg == RailingSideConfig.WallHandrailOnly)
                ? (p.StairWidth / 2.0)
                : RailingHelpers.GetLateralOffsetFromCenter(p, flightMount);

            // 180° U-merdivende dar ic kova boslugunda ic korkuluklarin cakismasini onle
            if (!topLandingOnly && plan.Landing != null && plan.Landing.Is180 && sideSign == plan.Landing.TurnSign)
            {
                double maxInnerLat = p.StairWidth / 2.0 + Math.Max(0.0, p.FlightGap / 2.0 - 25.0);
                if (latDist > maxInnerLat) latDist = Math.Max(p.StairWidth / 2.0 - 30.0, maxInnerLat);
            }

            List<RailNode> chain = RailingPathBuilder.BuildSidePathChain(p, plan, sideSign, latDist, flightH, landH, topLandingOnly);
            int cut = chain.FindIndex(n => n.BreakAfter);
            if (cut >= 0)
            {
                EmitRun(p, plan, sideSign, sideCfg, flightMount, landMount, flightH, landH, sideKey, chain.GetRange(0, cut + 1), res);
                EmitRun(p, plan, sideSign, sideCfg, flightMount, landMount, flightH, landH, sideKey + "2", chain.GetRange(cut + 1, chain.Count - cut - 1), res);
            }
            else
                EmitRun(p, plan, sideSign, sideCfg, flightMount, landMount, flightH, landH, sideKey, chain, res);
        }

        private static void EmitRun(
            StairParameters p, StairLayoutPlan plan, int sideSign, RailingSideConfig sideCfg,
            RailingMountType flightMount, RailingMountType landMount,
            double flightH, double landH, string sideKey, List<RailNode> chain, StairGeometryResult res)
        {
            if (chain.Count < 2) return;

            RailRunContext ctx = CreateContext(p, plan, res, sideSign, sideKey, flightMount, landMount, flightH, landH);
            List<PostPlacement> posts = RailingPostPlanner.PlanPosts(p, plan, chain);

            if (sideCfg == RailingSideConfig.WallHandrailOnly)
            {
                RailingRailBuilder.EmitWallHandrailOnly(ctx, chain, posts);
                return;
            }

            RailingMountBuilder.EmitStanchionsAndMounts(ctx, posts);
            RailingRailBuilder.EmitTopHandrail(ctx, chain);
            RailingRailBuilder.EmitBottomAndMidRails(ctx, chain, posts);
            RailingRailBuilder.EmitOffsetGrabRail(ctx, chain, posts);
            RailingInfillBuilder.EmitInfillAndKickplate(ctx, chain, posts);
        }

        private static RailRunContext CreateContext(
            StairParameters p, StairLayoutPlan plan, StairGeometryResult res,
            int sideSign, string sideKey, RailingMountType flightMount, RailingMountType landMount,
            double flightH, double landH)
        {
            string asmGroup, parentGroup, asmPre;
            bool asSubAsm;
            int asmNo;
            if (p.RailingAssemblyMode == RailingAssemblyMode.WeldedToStringer)
            {
                asmGroup = "STRINGER";
                parentGroup = null;
                asSubAsm = false;
                asmPre = string.IsNullOrEmpty(p.StringerAsmPrefix) ? "MR" : p.StringerAsmPrefix;
                asmNo = p.StringerAsmStart > 0 ? p.StringerAsmStart : 1;
            }
            else if (p.RailingAssemblyMode == RailingAssemblyMode.IndependentAssembly)
            {
                asmGroup = "RAILING_" + sideKey;
                parentGroup = null;
                asSubAsm = false;
                asmPre = string.IsNullOrEmpty(p.RailingAsmPrefix) ? "KRK" : p.RailingAsmPrefix;
                asmNo = p.RailingAsmStart > 0 ? p.RailingAsmStart : 1;
            }
            else
            {
                asmGroup = "RAILING_" + sideKey;
                parentGroup = "STRINGER";
                asSubAsm = true;
                asmPre = string.IsNullOrEmpty(p.RailingAsmPrefix) ? "KRK" : p.RailingAsmPrefix;
                asmNo = p.RailingAsmStart > 0 ? p.RailingAsmStart : 1;
            }

            string topProf = string.IsNullOrEmpty(p.RailingTopProfile) ? "D42.4*3.2" : p.RailingTopProfile;
            string midProf = string.IsNullOrEmpty(p.RailingMidProfile) ? "D33.7*2.6" : p.RailingMidProfile;
            string postProf = string.IsNullOrEmpty(p.RailingPostProfile) ? "D42.4*3.2" : p.RailingPostProfile;
            string balProf = string.IsNullOrEmpty(p.RailingBalusterProfile) ? "P20*20*2" : p.RailingBalusterProfile;

            double topH, topW, midH, midW, postH, postW;
            ProfileDimensionParser.Parse(topProf, out topH, out topW);
            ProfileDimensionParser.Parse(midProf, out midH, out midW);
            ProfileDimensionParser.Parse(postProf, out postH, out postW);

            string topMat = string.IsNullOrEmpty(p.RailingTopMaterial) ? "S235JR" : p.RailingTopMaterial;
            string topCls = string.IsNullOrEmpty(p.RailingTopClass) ? "7" : p.RailingTopClass;

            return new RailRunContext
            {
                Params = p,
                Plan = plan,
                Result = res,
                SideSign = sideSign,
                SideKey = sideKey,
                FlightMount = flightMount,
                LandingMount = landMount,
                FlightHeight = flightH,
                LandingHeight = landH,
                AsmGroup = asmGroup,
                ParentGroup = parentGroup,
                AsSubAsm = asSubAsm,
                AsmPrefix = asmPre,
                AsmStart = asmNo,
                IsMainPlaced = (p.RailingAssemblyMode == RailingAssemblyMode.WeldedToStringer),
                TopRailH = topH,
                TopRailW = topW,
                MidRailH = midH,
                MidRailW = midW,
                PostH = postH,
                PostW = postW,
                TopProf = topProf,
                TopMat = topMat,
                TopCls = topCls,
                TopName = string.IsNullOrEmpty(p.RailingTopName) ? "KUPESTE" : p.RailingTopName,
                TopPre = string.IsNullOrEmpty(p.RailingTopPartPrefix) ? "KP" : p.RailingTopPartPrefix,
                TopNo = p.RailingTopPartStart > 0 ? p.RailingTopPartStart : 1,
                MidProf = midProf,
                MidMat = string.IsNullOrEmpty(p.RailingMidMaterial) ? topMat : p.RailingMidMaterial,
                MidCls = string.IsNullOrEmpty(p.RailingMidClass) ? topCls : p.RailingMidClass,
                MidName = string.IsNullOrEmpty(p.RailingMidName) ? "ARA_KAYIT" : p.RailingMidName,
                MidPre = string.IsNullOrEmpty(p.RailingMidPartPrefix) ? "KA" : p.RailingMidPartPrefix,
                MidNo = p.RailingMidPartStart > 0 ? p.RailingMidPartStart : 1,
                PostProf = postProf,
                PostMat = string.IsNullOrEmpty(p.RailingPostMaterial) ? topMat : p.RailingPostMaterial,
                PostCls = string.IsNullOrEmpty(p.RailingPostClass) ? topCls : p.RailingPostClass,
                PostName = string.IsNullOrEmpty(p.RailingPostName) ? "DIKME" : p.RailingPostName,
                PostPre = string.IsNullOrEmpty(p.RailingPostPartPrefix) ? "KD" : p.RailingPostPartPrefix,
                PostNo = p.RailingPostPartStart > 0 ? p.RailingPostPartStart : 1,
                BalProf = balProf,
                BalMat = string.IsNullOrEmpty(p.RailingBalusterMaterial) ? topMat : p.RailingBalusterMaterial,
                BalCls = string.IsNullOrEmpty(p.RailingBalusterClass) ? topCls : p.RailingBalusterClass,
                BalName = string.IsNullOrEmpty(p.RailingBalusterName) ? "PARMAKLIK" : p.RailingBalusterName,
                BalPre = string.IsNullOrEmpty(p.RailingBalusterPartPrefix) ? "KB" : p.RailingBalusterPartPrefix,
                BalNo = p.RailingBalusterPartStart > 0 ? p.RailingBalusterPartStart : 1
            };
        }
    }
}
