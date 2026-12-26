using System;
using System.Collections.Generic;
using StairCore.Engines.Railing;
using StairCore.Math3D;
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

            var hosts = MountHosts.Collect(res);
            if (leftCfg != RailingSideConfig.None) BuildSide(p, plan, +1, leftCfg, "L", false, hosts, res);
            if (rightCfg != RailingSideConfig.None) BuildSide(p, plan, -1, rightCfg, "R", false, hosts, res);

            // Ust sahanlikta her iki taraf istendiyse, eksik kalan karsi sahanlik kenarini da uret
            if (plan.TopLanding != null && p.RailingTopLandingSides == 2)
            {
                if (leftCfg == RailingSideConfig.None) BuildSide(p, plan, +1, RailingSideConfig.FullGuardrail, "L", true, hosts, res);
                if (rightCfg == RailingSideConfig.None) BuildSide(p, plan, -1, RailingSideConfig.FullGuardrail, "R", true, hosts, res);
            }
        }

        private static void Warn(StairGeometryResult res, string s) { if (!res.Warnings.Contains(s)) res.Warnings.Add(s); }

        private static void BuildSide(StairParameters p, StairLayoutPlan plan, int side, RailingSideConfig cfg, string key, bool topOnly, List<HostFace> hosts, StairGeometryResult res)
        {
            bool wall = cfg == RailingSideConfig.WallHandrailOnly;
            RailRunContext probe = CreateContext(p, plan, res, key);
            bool hollow;
            double face = RailingHelpers.StringerFace(p, plan, hosts, side, out hollow);
            bool inset = face < p.StairWidth / 2.0 - 5.0 && RailingHelpers.StringerInset(p, plan, hosts, side);
            RailingMountType flight = RailingHelpers.ResolveFlightMount(p, face, hollow, inset);
            if (p.RailingInfill == RailingInfillType.StepMountedBalusters && RailingHelpers.IsSideMount(flight) && !wall)
            {
                if (p.RailingMountType != RailingMountType.AutoByStringer) Warn(res, "Basamağa dikilen parmaklıkta dikmeler de basamağın üstüne oturur; yandan bağlantı kullanılmadı.");
                flight = RailingMountType.TopWelded;
            }
            // Donerin dis limonunun ustu duz gider, korkuluk ise egimli: ust kenara oturan kayit saca carpar
            if (!wall && plan.Winders.Count > 0 && p.StringerType == StringerType.PlateStraight && !RailingHelpers.IsSideMount(flight) && p.RailingInfill != RailingInfillType.StepMountedBalusters)
            {
                if (p.RailingMountType != RailingMountType.AutoByStringer) Warn(res, "Döner basamaklı düz sac limonda korkuluk sacın üstüne oturmaz; dikmeler yandan plakayla bağlandı.");
                flight = RailingMountType.SideBoltedPlate;
            }
            double halfW = p.StairWidth / 2.0;
            double lat = wall ? halfW : Lateral(p, probe, flight, face);
            if (inset && !wall && flight == RailingMountType.SideWelded) lat += 5.0; // dikme basamagin yanindan gecer, ona degmez

            // Dar kovada iki ic korkuluk yan yana sigmiyorsa dikmeler basamagin ustune alinir
            if (!wall && !topOnly && plan.Landing != null && plan.Landing.Is180 && side == plan.Landing.TurnSign)
            {
                double free = p.StairWidth + Math.Max(0.0, p.FlightGap) - 2.0 * lat - Math.Max(probe.TopRailW, probe.PostLat);
                if (free < 40.0)
                {
                    if (RailingHelpers.IsSideMount(flight)) flight = RailingMountType.TopWelded;
                    lat = Math.Max(10.0, halfW - Math.Max(p.RailingSideOffset, probe.PostLat / 2.0 + 5.0));
                    Warn(res, "Kova boşluğu iki korkuluk için dar; iç korkuluk dikmeleri basamağın üstüne alındı.");
                }
            }

            RailingMountType land = RailingHelpers.ResolveLandingMount(p, flight);
            if (RailingHelpers.IsSideMount(land) != RailingHelpers.IsSideMount(flight))
            {
                if (!wall) Warn(res, "Sahanlık dikme bağlantısı kol bağlantısıyla aynı hatta kalamıyor; kol bağlantısı kullanıldı.");
                land = flight;
            }

            List<RailPath> paths = RailPathBuilder.Build(p, plan, side, lat, topOnly);
            for (int i = 0; i < paths.Count; i++)
            {
                RailRunContext ctx = CreateContext(p, plan, res, i == 0 ? key : key + (i + 1));
                ctx.Path = paths[i];
                ctx.Hosts = hosts;
                ctx.Lateral = lat;
                ctx.FlightMount = flight;
                ctx.LandingMount = land;
                ctx.OnInsetStringer = inset && flight == RailingMountType.SideWelded;
                ctx.Path.JumpInset = Math.Max(probe.PostRun, RailingHelpers.IsSideMount(flight) ? p.RailingMountPlateWidth : p.RailingMountPlateLength) / 2.0 + 15.0;
                ctx.TopLine = ctx.Path.Line(ctx.FlightHeight - ctx.TopRailH / 2.0, ctx.LandingHeight - ctx.TopRailH / 2.0);
                ctx.Posts = RailingPostPlanner.Plan(ctx, wall);
                if (wall) { RailingRailBuilder.EmitWallHandrailOnly(ctx); continue; }
                RailingMountBuilder.Emit(ctx);
                RailingRailBuilder.EmitTopHandrail(ctx);
                RailingRailBuilder.EmitBottomAndMidRails(ctx);
                RailingRailBuilder.EmitOffsetGrabRail(ctx);
                RailingInfillBuilder.Emit(ctx);
            }
        }

        /// <summary>Merdivensiz korkuluk. pts: doseme kenari (kapali hatta ilk ve son nokta aynidir).</summary>
        internal static void GenerateRun(StairParameters p, StairLayoutPlan plan, List<Point3> pts, int side, bool closed, RailingRunInput input, StairGeometryResult res)
        {
            RailRunContext ctx = CreateContext(p, plan, res, "1");
            RailingMountType mount = p.RailingMountType;
            bool wall = input.WallHandrailOnly, sideMount = RailingHelpers.IsSideMount(mount);
            double half = ctx.PostLat / 2.0, thk = RailingMountBuilder.PlateThk(p), lat;
            if (wall) lat = 0;
            else if (mount == RailingMountType.SideWelded) lat = half;
            else if (mount == RailingMountType.SideBoltedPlate) lat = thk + half;
            else if (sideMount) lat = Math.Max(thk + half + 15.0, p.RailingSideOffset);
            else lat = -Math.Max(mount == RailingMountType.TopBasePlate ? Math.Max(half, p.RailingMountPlateWidth / 2.0) : half, p.RailingSideOffset);

            ctx.Path = RailPathBuilder.FromPoints(p, pts, side, lat);
            if (ctx.Path == null) { res.Errors.Add("Kenarlardan biri bu bağlantı için çok kısa; noktaları veya kenar mesafesini değiştirin."); return; }
            if (closed) { ctx.Path.A = 0; ctx.Path.B = ctx.Path.Length; }
            ctx.Standalone = true; ctx.Closed = closed;
            ctx.Floor = Math.Max(0.0, input.FloorFinish);
            ctx.FlightHeight += ctx.Floor; ctx.LandingHeight += ctx.Floor;
            ctx.Lateral = Math.Max(0.0, lat);
            ctx.FlightMount = ctx.LandingMount = mount;
            ctx.Hosts = EdgeFaces(pts, side, closed, Math.Max(20.0, input.EdgeDepth));
            ctx.Path.JumpInset = Math.Max(ctx.PostRun, sideMount ? p.RailingMountPlateWidth : p.RailingMountPlateLength) / 2.0 + 15.0;
            ctx.TopLine = ctx.Path.Line(ctx.FlightHeight - ctx.TopRailH / 2.0, ctx.LandingHeight - ctx.TopRailH / 2.0);
            ctx.Posts = RailingPostPlanner.Plan(ctx, wall);
            if (wall) { RailingRailBuilder.EmitWallHandrailOnly(ctx); return; }
            RailingMountBuilder.Emit(ctx);
            RailingRailBuilder.EmitTopHandrail(ctx);
            RailingRailBuilder.EmitBottomAndMidRails(ctx);
            RailingRailBuilder.EmitOffsetGrabRail(ctx);
            RailingInfillBuilder.Emit(ctx);
        }

        /// <summary>Secilen kenarin dis yuzleri: yandan baglanti bunlara yaslanir. Model parcasi degildir, delik yalniz plakaya acilir.</summary>
        private static List<HostFace> EdgeFaces(List<Point3> pts, int side, bool closed, double depth)
        {
            // Kapali hat bir kenarin ortasindan baslar; o kenar burada tek yuzdur
            if (closed) { pts = pts.GetRange(1, pts.Count - 2); pts.Add(pts[0]); }
            var list = new List<HostFace>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 n = RailPathBuilder.Outward(pts[i], pts[i + 1], side), al = new Vector3(-n.Y, n.X, 0);
                double t = MountHosts.Dot(pts[i + 1] - pts[i], al);
                list.Add(new HostFace { Tag = "FLOOR", IsStringer = true, Normal = n, Along = al, Origin = pts[i],
                    Outline = new List<double[]> { new[] { 0.0, pts[i].Z - depth }, new[] { t, pts[i + 1].Z - depth }, new[] { t, pts[i + 1].Z }, new[] { 0.0, pts[i].Z } } });
            }
            return list;
        }

        /// <summary>Kol ekseninden korkuluk eksenine: dikme, arkasindaki plakaya/yuze tam deger.</summary>
        private static double Lateral(StairParameters p, RailRunContext c, RailingMountType mount, double stringerFace)
        {
            double halfW = p.StairWidth / 2.0, half = c.PostLat / 2.0, thk = RailingMountBuilder.PlateThk(p);
            if (!RailingHelpers.IsSideMount(mount))
            {
                if (p.StringerType == StringerType.PlateStraight) return halfW + Math.Max(1.0, p.PlateThickness) / 2.0;
                double need = mount == RailingMountType.TopBasePlate ? Math.Max(half, p.RailingMountPlateWidth / 2.0) : half;
                return Math.Max(10.0, halfW - Math.Min(Math.Max(need, p.RailingSideOffset), halfW * 0.45));
            }
            double face = mount == RailingMountType.TreadSideMounted ? halfW : Math.Max(halfW, stringerFace);
            if (mount == RailingMountType.TreadSideMounted && (p.StringerType == StringerType.PlateStraight || p.StringerType == StringerType.PlateSawtooth)) face = Math.Max(halfW, stringerFace);
            if (mount == RailingMountType.SideWelded || mount == RailingMountType.TreadSideMounted) return face + half;
            if (mount == RailingMountType.SideBoltedPlate) return face + thk + half;
            return face + Math.Max(thk + half + 15.0, p.RailingSideOffset);
        }

        private static RailRunContext CreateContext(
            StairParameters p, StairLayoutPlan plan, StairGeometryResult res,
            string sideKey)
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
            RailingHelpers.VerticalAndSide(topProf, p.RailingTopRotation, out topH, out topW);
            RailingHelpers.VerticalAndSide(midProf, p.RailingMidRotation, out midH, out midW);
            // Dikme: Top/Below donusunde profil yuksekligi merdivenin enine (guclu yon), Front/Back'te boyuna bakar
            RailingHelpers.VerticalAndSide(postProf, p.RailingPostRotation, out postH, out postW);
            double takeLat = postH, takeRun = postW;
            if (p.RailingPostStyle == RailingPostStyle.TwinFlatBar)
            {
                double g = Math.Max(4.0, p.RailingTwinGap);
                if (postW < postH) takeRun = g + 2.0 * postW; else takeLat = g + 2.0 * postH;
            }
            double flightH = p.RailingFlightHeight > 100.0 ? p.RailingFlightHeight : 950.0;
            double landH = p.RailingTransitionMode == RailingTransitionMode.UniformHeight ? flightH : (p.RailingLandingHeight > 100.0 ? p.RailingLandingHeight : 1100.0);

            string topMat = string.IsNullOrEmpty(p.RailingTopMaterial) ? "S235JR" : p.RailingTopMaterial;
            string topCls = string.IsNullOrEmpty(p.RailingTopClass) ? "7" : p.RailingTopClass;

            return new RailRunContext
            {
                Params = p,
                Plan = plan,
                Result = res,
                SideKey = sideKey,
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
                LeafLat = postH,
                LeafRun = postW,
                PostLat = takeLat,
                PostRun = takeRun,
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
