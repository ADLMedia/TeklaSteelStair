using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines
{
    public interface ITreadGenerator
    {
        void Generate(StairParameters p, StairLayoutPlan plan, StairGeometryResult result);
    }

    /// <summary>
    /// Profilli cerceve + ara kayitli basamaklar (duz kollar ve 90° doner basamaklar).
    /// 45° gonye kesim (Miter45), doner basamak dikey/yatay/radyal ara kayitlar ve
    /// opsiyonel ust sac kaplama destekler.
    /// </summary>
    public class FramedTreadGenerator : ITreadGenerator
    {
        public void Generate(StairParameters p, StairLayoutPlan plan, StairGeometryResult res)
        {
            string frameName = string.IsNullOrEmpty(p.TreadName) ? "BASAMAK" : p.TreadName;
            string stiffName = string.IsNullOrEmpty(p.TreadStiffenerName) ? "KAYIT" : p.TreadStiffenerName;
            string stiffMat = string.IsNullOrEmpty(p.TreadStiffenerMaterial) ? p.TreadMaterial : p.TreadStiffenerMaterial;
            string stiffCls = string.IsNullOrEmpty(p.TreadStiffenerClass) ? p.TreadClass : p.TreadStiffenerClass;

            string fPartPre = string.IsNullOrEmpty(p.TreadPartPrefix) ? "B" : p.TreadPartPrefix;
            int fPartNo = p.TreadPartStart > 0 ? p.TreadPartStart : 1;
            string kPartPre = string.IsNullOrEmpty(p.StiffPartPrefix) ? "K" : p.StiffPartPrefix;
            int kPartNo = p.StiffPartStart > 0 ? p.StiffPartStart : 1;
            string asmPre = string.IsNullOrEmpty(p.TreadAsmPrefix) ? "BSM" : p.TreadAsmPrefix;
            int asmNo = p.TreadAsmStart > 0 ? p.TreadAsmStart : 1;

            bool miter = (p.TreadCornerType == CornerJointType.Miter45);
            double coverThk = (p.TreadCoverEnabled && p.TreadCoverThickness > 0) ? p.TreadCoverThickness : 0.0;
            double coverGap = Math.Max(0.0, p.TreadCoverEdgeGap);
            string covMat = string.IsNullOrEmpty(p.TreadCoverMaterial) ? p.TreadMaterial : p.TreadCoverMaterial;
            string covCls = string.IsNullOrEmpty(p.TreadCoverClass) ? p.TreadClass : p.TreadCoverClass;
            string covName = string.IsNullOrEmpty(p.TreadCoverName) ? frameName + "_SAC" : p.TreadCoverName;
            string covPre = string.IsNullOrEmpty(p.TreadCoverPartPrefix) ? fPartPre : p.TreadCoverPartPrefix;
            int covNo = p.TreadCoverPartStart > 0 ? p.TreadCoverPartStart : fPartNo;

            // 1) Duz kollardaki dikdortgen basamaklar
            string asmParent; bool asmSub, asmSite;
            ResolveParentLink(p.TreadAssemblyMode, out asmParent, out asmSub, out asmSite);
            double sideGap = Math.Max(0.0, p.TreadSideGap);
            foreach (FlightSegment fl in plan.Flights)
            {
                double W = Math.Max(20.0, fl.Width - 2.0 * sideGap);
                double yMin = -W / 2.0, yMax = W / 2.0;

                for (int i = 0; i < fl.TreadCount; i++)
                {
                    int gIdx = fl.FirstGlobalStepIndex + i;
                    string groupId = "TREAD_" + (gIdx + 1);
                    double zFinished = (i + 1) * fl.RiserHeight;
                    double zFrameTop = zFinished - coverThk;
                    double xFront = i * fl.Going - p.TreadNosing;
                    double xBack = (i + 1) * fl.Going;

                    var bFront = Make(
                        fl.ToWorld(xFront, yMin, zFrameTop), fl.ToWorld(xFront, yMax, zFrameTop),
                        p.TreadFrameProfile, p.TreadMaterial, fPartPre, fPartNo, asmPre, asmNo, frameName, p.TreadClass,
                        BeamPlane.Right, BeamDepth.Behind, p.TreadFrameRotation,
                        BeamRole.TreadFront, gIdx, fl.Index, fl.DirX, groupId, isMain: true, parentGroup: asmParent, asSubAssembly: asmSub, asSiteWeld: asmSite);

                    var bBack = Make(
                        fl.ToWorld(xBack, yMin, zFrameTop), fl.ToWorld(xBack, yMax, zFrameTop),
                        p.TreadFrameProfile, p.TreadMaterial, fPartPre, fPartNo, asmPre, asmNo, frameName, p.TreadClass,
                        BeamPlane.Left, BeamDepth.Behind, p.TreadFrameRotation,
                        BeamRole.TreadBack, gIdx, fl.Index, fl.DirX, groupId, isMain: false, parentGroup: null, asSubAssembly: false);

                    var bLeft = Make(
                        fl.ToWorld(xFront, yMax, zFrameTop), fl.ToWorld(xBack, yMax, zFrameTop),
                        p.TreadFrameProfile, p.TreadMaterial, fPartPre, fPartNo, asmPre, asmNo, frameName, p.TreadClass,
                        BeamPlane.Right, BeamDepth.Behind, p.TreadFrameRotation,
                        BeamRole.TreadLeft, gIdx, fl.Index, fl.DirX, groupId, isMain: false, parentGroup: null, asSubAssembly: false);

                    var bRight = Make(
                        fl.ToWorld(xFront, yMin, zFrameTop), fl.ToWorld(xBack, yMin, zFrameTop),
                        p.TreadFrameProfile, p.TreadMaterial, fPartPre, fPartNo, asmPre, asmNo, frameName, p.TreadClass,
                        BeamPlane.Left, BeamDepth.Behind, p.TreadFrameRotation,
                        BeamRole.TreadRight, gIdx, fl.Index, fl.DirX, groupId, isMain: false, parentGroup: null, asSubAssembly: false);

                    if (miter)
                    {
                        ApplyRectMiterFittings(
                            bFront, bBack, bLeft, bRight,
                            fl.ToWorld(xFront, yMin, zFrameTop),
                            fl.ToWorld(xFront, yMax, zFrameTop),
                            fl.ToWorld(xBack, yMax, zFrameTop),
                            fl.ToWorld(xBack, yMin, zFrameTop),
                            fl.DirX, fl.DirY);
                    }

                    bLeft.PartTag = "TRD_L_" + gIdx;
                    bRight.PartTag = "TRD_R_" + gIdx;

                    res.Beams.Add(bFront);
                    res.Beams.Add(bBack);
                    res.Beams.Add(bLeft);
                    res.Beams.Add(bRight);

                    int n = p.TreadStiffenerCount;
                    for (int k = 1; k <= n; k++)
                    {
                        double y = yMin + k * W / (n + 1);
                        res.Beams.Add(Make(
                            fl.ToWorld(xFront, y, zFrameTop), fl.ToWorld(xBack, y, zFrameTop),
                            p.TreadStiffenerProfile, stiffMat, kPartPre, kPartNo, asmPre, asmNo, stiffName, stiffCls,
                            BeamPlane.Middle, BeamDepth.Behind, p.TreadStiffenerRotation,
                            BeamRole.TreadStiffener, gIdx, fl.Index, fl.DirX, groupId, isMain: false, parentGroup: null, asSubAssembly: false));
                    }

                    // Opsiyonel ust kaplama saci (kenar boslugu kadar iceriden, ust yuzu tam bitis kotunda)
                    if (coverThk > 0)
                    {
                        double cxF = xFront + coverGap;
                        double cxB = xBack - coverGap;
                        double cyMin = yMin + coverGap;
                        double cyMax = yMax - coverGap;
                        if (cxB > cxF + 2.0 && cyMax > cyMin + 2.0)
                        {
                            res.Plates.Add(new ContourPlateSpec
                            {
                                Points = new List<Point3>
                                {
                                    fl.ToWorld(cxF, cyMin, zFinished),
                                    fl.ToWorld(cxB, cyMin, zFinished),
                                    fl.ToWorld(cxB, cyMax, zFinished),
                                    fl.ToWorld(cxF, cyMax, zFinished)
                                },
                                Thickness = coverThk,
                                Material = covMat,
                                Name = covName,
                                PartPrefix = covPre,
                                PartStartNumber = covNo,
                                AssemblyPrefix = asmPre,
                                AssemblyStartNumber = asmNo,
                                Class = covCls,
                                DepthPosition = BeamDepth.Behind,
                                AssemblyGroup = groupId,
                                IsGroupMainPart = false,
                                PartTag = "CVR_" + groupId
                            });
                        }
                    }
                }
            }

            // 2) 90° Doner (Winder) basamaklar: poligon cerceve + acili gonye + dikey/yatay/radyal ara kayitlar + opsiyonel ust sac
            double frameHorizW = GetHorizontalProfileWidth(p.TreadFrameProfile, p.TreadFrameRotation);
            foreach (WinderStep ws in plan.Winders)
            {
                string groupId = "TREAD_" + (ws.GlobalStepIndex + 1);
                int cnt = ws.Polygon.Count;
                if (cnt < 3) continue;

                double zFinished = ws.TopZ;
                double zFrameTop = zFinished - coverThk;
                var framePoly = new List<Point3>(cnt);
                for (int i = 0; i < cnt; i++)
                    framePoly.Add(new Point3(ws.Polygon[i].X, ws.Polygon[i].Y, zFrameTop));

                // Kose aciortay gonye duzlemleri (Miter45 seciliyse tum koselere uygulanir)
                PlaneSpec[] cornerMiters = miter ? ComputePolygonMiterPlanes(framePoly) : null;

                bool winderMainPlaced = false;
                for (int e = 0; e < cnt; e++)
                {
                    Point3 a = framePoly[e];
                    Point3 b = framePoly[(e + 1) % cnt];
                    if (a.DistanceTo(b) < 5.0) continue;
                    bool edgeIsMain = !winderMainPlaced;
                    winderMainPlaced = true;
                    // CCW poligon: kenar boyunca sol iceridir => Plane = Left
                    var edgeBeam = Make(
                        a, b, p.TreadFrameProfile, p.TreadMaterial, fPartPre, fPartNo, asmPre, asmNo, frameName, p.TreadClass,
                        BeamPlane.Left, BeamDepth.Behind, p.TreadFrameRotation,
                        BeamRole.Generic, ws.GlobalStepIndex, 0, new Vector3(1, 0, 0),
                        groupId, isMain: edgeIsMain, parentGroup: (edgeIsMain ? asmParent : null), asSubAssembly: (edgeIsMain && asmSub), asSiteWeld: (edgeIsMain && asmSite));

                    if (miter && cornerMiters != null)
                    {
                        edgeBeam.IsMitered = true;
                        edgeBeam.StartFitting = cornerMiters[e];
                        edgeBeam.EndFitting = cornerMiters[(e + 1) % cnt];
                    }
                    res.Beams.Add(edgeBeam);
                }

                // Ic ara kayitlar: VerticalY (varsayilan dikey), HorizontalX veya Radial
                int nStiff = p.TreadStiffenerCount;
                if (nStiff > 0)
                {
                    var insetPoly = InsetConvexPolygonXY(framePoly, frameHorizW);
                    if (insetPoly != null && insetPoly.Count >= 3)
                    {
                        AddWinderStiffeners(
                            insetPoly, ws, zFrameTop, nStiff, p.WinderStiffDir,
                            p.TreadStiffenerProfile, stiffMat, kPartPre, kPartNo, asmPre, asmNo, stiffName, stiffCls,
                            p.TreadStiffenerRotation, groupId, res);
                    }
                }

                // Opsiyonel doner basamak ust kaplama saci
                if (coverThk > 0)
                {
                    var coverPoly = coverGap > 1e-3 ? InsetConvexPolygonXY(ws.Polygon, coverGap) : new List<Point3>(ws.Polygon);
                    if (coverPoly != null && coverPoly.Count >= 3)
                    {
                        var raised = new List<Point3>(coverPoly.Count);
                        foreach (var pt in coverPoly)
                            raised.Add(new Point3(pt.X, pt.Y, zFinished));
                        res.Plates.Add(new ContourPlateSpec
                        {
                            Points = raised,
                            Thickness = coverThk,
                            Material = covMat,
                            Name = covName,
                            PartPrefix = covPre,
                            PartStartNumber = covNo,
                            AssemblyPrefix = asmPre,
                            AssemblyStartNumber = asmNo,
                            Class = covCls,
                            DepthPosition = BeamDepth.Behind,
                            AssemblyGroup = groupId,
                            IsGroupMainPart = false,
                                PartTag = "CVR_" + groupId
                        });
                    }
                }
            }
        }

        internal static void ApplyRectMiterFittings(
            BeamSpec bFront, BeamSpec bBack, BeamSpec bLeft, BeamSpec bRight,
            Point3 cFM, Point3 cFP, Point3 cBP, Point3 cBM,
            Vector3 dirX, Vector3 dirY)
        {
            Vector3 zUp = new Vector3(0, 0, 1);
            var fitFM = new PlaneSpec { Origin = cFM, AxisX = (dirX + dirY).Normalized(), AxisY = zUp };
            var fitFP = new PlaneSpec { Origin = cFP, AxisX = (dirX - dirY).Normalized(), AxisY = zUp };
            var fitBP = new PlaneSpec { Origin = cBP, AxisX = (dirX * -1.0 - dirY).Normalized(), AxisY = zUp };
            var fitBM = new PlaneSpec { Origin = cBM, AxisX = (dirX * -1.0 + dirY).Normalized(), AxisY = zUp };

            bFront.IsMitered = true; bFront.StartFitting = fitFM; bFront.EndFitting = fitFP;
            bBack.IsMitered = true;  bBack.StartFitting = fitBM;  bBack.EndFitting = fitBP;
            bLeft.IsMitered = true;  bLeft.StartFitting = fitFP;  bLeft.EndFitting = fitBP;
            bRight.IsMitered = true; bRight.StartFitting = fitFM; bRight.EndFitting = fitBM;
        }

        private static PlaneSpec[] ComputePolygonMiterPlanes(List<Point3> poly)
        {
            int n = poly.Count;
            var planes = new PlaneSpec[n];
            Vector3 zUp = new Vector3(0, 0, 1);
            for (int i = 0; i < n; i++)
            {
                Point3 prev = poly[(i - 1 + n) % n];
                Point3 curr = poly[i];
                Point3 next = poly[(i + 1) % n];
                Vector3 uPrev = (prev - curr).Normalized();
                Vector3 uNext = (next - curr).Normalized();
                Vector3 bis = uPrev + uNext;
                if (bis.Length < 1e-6)
                    bis = new Vector3(-uNext.Y, uNext.X, 0);
                planes[i] = new PlaneSpec
                {
                    Origin = curr,
                    AxisX = bis.Normalized(),
                    AxisY = zUp
                };
            }
            return planes;
        }

        private static void AddWinderStiffeners(
            List<Point3> insetPoly, WinderStep ws, double zTop, int nStiff, StiffenerDirection dir,
            string profile, string mat, string partPre, int partNo, string asmPre, int asmNo,
            string name, string cls, ProfileRotation rot, string groupId, StairGeometryResult res)
        {
            if (dir == StiffenerDirection.Radial)
            {
                int cnt = ws.Polygon.Count;
                if (cnt < 3) return;
                Point3 oppA = ws.FrontOuter;
                Point3 oppB = ws.BackOuter;
                for (int k = 1; k <= nStiff; k++)
                {
                    double t = (double)k / (nStiff + 1);
                    Point3 target = new Point3(
                        oppA.X + (oppB.X - oppA.X) * t,
                        oppA.Y + (oppB.Y - oppA.Y) * t,
                        zTop);
                    Point3 pA, pB;
                    Vector3 edgeA, edgeB;
                    if (ClipLineToConvexPolygonXY(ws.Pivot, (target - ws.Pivot).Normalized(), insetPoly, zTop, out pA, out pB, out edgeA, out edgeB))
                    {
                        if (pA.DistanceTo(pB) < 20.0) continue;
                        EmitClippedStiffener(pA, pB, edgeA, edgeB, profile, mat, partPre, partNo, asmPre, asmNo, name, cls, rot, ws.GlobalStepIndex, groupId, res);
                    }
                }
                return;
            }

            double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;
            foreach (var pt in insetPoly)
            {
                if (pt.X < minX) minX = pt.X;
                if (pt.X > maxX) maxX = pt.X;
                if (pt.Y < minY) minY = pt.Y;
                if (pt.Y > maxY) maxY = pt.Y;
            }

            if (dir == StiffenerDirection.VerticalY)
            {
                // Dikey ara kayitlar (Y eksenine paralel, X boyunca esit aralikli, poligona tam kirpilmis)
                double spanX = maxX - minX;
                if (spanX < 10.0) return;
                for (int k = 1; k <= nStiff; k++)
                {
                    double x = minX + k * spanX / (nStiff + 1);
                    Point3 pA, pB;
                    Vector3 edgeA, edgeB;
                    if (ClipLineToConvexPolygonXY(new Point3(x, minY, zTop), new Vector3(0, 1, 0), insetPoly, zTop, out pA, out pB, out edgeA, out edgeB))
                    {
                        if (pA.DistanceTo(pB) < 20.0) continue;
                        EmitClippedStiffener(pA, pB, edgeA, edgeB, profile, mat, partPre, partNo, asmPre, asmNo, name, cls, rot, ws.GlobalStepIndex, groupId, res);
                    }
                }
            }
            else
            {
                // Yatay ara kayitlar (X eksenine paralel, Y boyunca esit aralikli, poligona tam kirpilmis)
                double spanY = maxY - minY;
                if (spanY < 10.0) return;
                for (int k = 1; k <= nStiff; k++)
                {
                    double y = minY + k * spanY / (nStiff + 1);
                    Point3 pA, pB;
                    Vector3 edgeA, edgeB;
                    if (ClipLineToConvexPolygonXY(new Point3(minX, y, zTop), new Vector3(1, 0, 0), insetPoly, zTop, out pA, out pB, out edgeA, out edgeB))
                    {
                        if (pA.DistanceTo(pB) < 20.0) continue;
                        EmitClippedStiffener(pA, pB, edgeA, edgeB, profile, mat, partPre, partNo, asmPre, asmNo, name, cls, rot, ws.GlobalStepIndex, groupId, res);
                    }
                }
            }
        }

        private static void EmitClippedStiffener(
            Point3 pA, Point3 pB, Vector3 edgeA, Vector3 edgeB,
            string profile, string mat, string partPre, int partNo, string asmPre, int asmNo,
            string name, string cls, ProfileRotation rot, int stepIdx, string groupId, StairGeometryResult res)
        {
            Vector3 zUp = new Vector3(0, 0, 1);
            var beam = Make(
                pA, pB, profile, mat, partPre, partNo, asmPre, asmNo, name, cls,
                BeamPlane.Middle, BeamDepth.Behind, rot,
                BeamRole.Generic, stepIdx, 0, (pB - pA).Normalized(),
                groupId, isMain: false, parentGroup: null, asSubAssembly: false);
            beam.IsMitered = true;
            if (edgeA.Length > 1e-6)
                beam.StartFitting = new PlaneSpec { Origin = pA, AxisX = edgeA.Normalized(), AxisY = zUp };
            if (edgeB.Length > 1e-6)
                beam.EndFitting = new PlaneSpec { Origin = pB, AxisX = edgeB.Normalized(), AxisY = zUp };
            res.Beams.Add(beam);
        }

        /// <summary>
        /// CCW disbukey 2D poligonu her kenar boyunca iceri dogru 'offset' kadar daraltir.
        /// </summary>
        internal static List<Point3> InsetConvexPolygonXY(List<Point3> ccwPoly, double offset)
        {
            int n = ccwPoly.Count;
            if (n < 3) return null;
            if (offset <= 1e-6) return new List<Point3>(ccwPoly);

            // Her kenari ic normal yonunde offset kadar kaydir
            var ox = new double[n];
            var oy = new double[n];
            var dx = new double[n];
            var dy = new double[n];

            for (int i = 0; i < n; i++)
            {
                Point3 a = ccwPoly[i];
                Point3 b = ccwPoly[(i + 1) % n];
                double ex = b.X - a.X, ey = b.Y - a.Y;
                double len = Math.Sqrt(ex * ex + ey * ey);
                if (len < 1e-6) return null;
                ex /= len; ey /= len;
                // CCW ic normal = (-ey, ex)
                double nx = -ey, ny = ex;
                ox[i] = a.X + nx * offset;
                oy[i] = a.Y + ny * offset;
                dx[i] = ex;
                dy[i] = ey;
            }

            var result = new List<Point3>(n);
            double z = ccwPoly[0].Z;
            for (int i = 0; i < n; i++)
            {
                int prev = (i - 1 + n) % n;
                double det = dx[prev] * dy[i] - dy[prev] * dx[i];
                if (Math.Abs(det) < 1e-9) return null;
                double rx = ox[i] - ox[prev];
                double ry = oy[i] - oy[prev];
                double t = (rx * dy[i] - ry * dx[i]) / det;
                result.Add(new Point3(ox[prev] + t * dx[prev], oy[prev] + t * dy[prev], z));
            }

            // Ters donmus (cok kucuk alan) poligonu reddet
            double area = 0;
            for (int i = 0; i < result.Count; i++)
            {
                Point3 p1 = result[i], p2 = result[(i + 1) % result.Count];
                area += p1.X * p2.Y - p2.X * p1.Y;
            }
            if (0.5 * area < 25.0) return null;
            return result;
        }

        /// <summary>
        /// Sonsuz dogruyu (origin + t * dir) CCW disbukey poligona kirpar; giris/cikis noktalarini ve kesilen kenar vektorlerini dondurur.
        /// </summary>
        private static bool ClipLineToConvexPolygonXY(
            Point3 origin, Vector3 dir, List<Point3> ccwPoly, double z,
            out Point3 pA, out Point3 pB, out Vector3 edgeA, out Vector3 edgeB)
        {
            pA = default(Point3); pB = default(Point3);
            edgeA = default(Vector3); edgeB = default(Vector3);

            double tMin = double.NegativeInfinity;
            double tMax = double.PositiveInfinity;
            int hitMinEdge = -1, hitMaxEdge = -1;

            int n = ccwPoly.Count;
            for (int i = 0; i < n; i++)
            {
                Point3 a = ccwPoly[i];
                Point3 b = ccwPoly[(i + 1) % n];
                double ex = b.X - a.X, ey = b.Y - a.Y;
                // CCW ic normal = (-ey, ex). Ic yariduzlem: (P - a) . n >= 0
                double nx = -ey, ny = ex;
                double num = (origin.X - a.X) * nx + (origin.Y - a.Y) * ny;
                double den = dir.X * nx + dir.Y * ny;

                if (Math.Abs(den) < 1e-9)
                {
                    if (num < -1e-6) return false;
                }
                else
                {
                    double t = -num / den;
                    if (den > 0)
                    {
                        if (t > tMin) { tMin = t; hitMinEdge = i; }
                    }
                    else
                    {
                        if (t < tMax) { tMax = t; hitMaxEdge = i; }
                    }
                }
            }

            if (tMax <= tMin + 1e-4 || double.IsInfinity(tMin) || double.IsInfinity(tMax))
                return false;

            pA = new Point3(origin.X + tMin * dir.X, origin.Y + tMin * dir.Y, z);
            pB = new Point3(origin.X + tMax * dir.X, origin.Y + tMax * dir.Y, z);
            if (hitMinEdge >= 0)
            {
                Point3 a = ccwPoly[hitMinEdge], b = ccwPoly[(hitMinEdge + 1) % n];
                edgeA = new Vector3(b.X - a.X, b.Y - a.Y, 0);
            }
            if (hitMaxEdge >= 0)
            {
                Point3 a = ccwPoly[hitMaxEdge], b = ccwPoly[(hitMaxEdge + 1) % n];
                edgeB = new Vector3(b.X - a.X, b.Y - a.Y, 0);
            }
            return true;
        }

        internal static double GetHorizontalProfileWidth(string profile, ProfileRotation rot)
        {
            double h, w;
            ProfileDimensionParser.Parse(profile, out h, out w);
            return (rot == ProfileRotation.Front || rot == ProfileRotation.Back) ? h : w;
        }

        internal static void ResolveParentLink(ComponentAssemblyMode mode, out string parentGroup, out bool asSubAssembly, out bool asSiteWeld)
        {
            switch (mode)
            {
                case ComponentAssemblyMode.SiteWelded:
                    parentGroup = "STRINGER"; asSubAssembly = false; asSiteWeld = true; break;
                case ComponentAssemblyMode.SubAssemblyToStringer:
                    parentGroup = "STRINGER"; asSubAssembly = true; asSiteWeld = false; break;
                default:
                    parentGroup = null; asSubAssembly = false; asSiteWeld = false; break;
            }
        }

        internal static BeamSpec Make(
            Point3 a, Point3 b, string profile, string material,
            string partPre, int partStart, string asmPre, int asmStart,
            string name, string cls,
            BeamPlane plane, BeamDepth depth, ProfileRotation rot,
            BeamRole role, int treadIndex, int flightIndex, Vector3 flightDir,
            string groupId, bool isMain, string parentGroup, bool asSubAssembly, bool asSiteWeld = false)
        {
            return new BeamSpec
            {
                Start = a,
                End = b,
                Profile = profile,
                Material = material,
                PartPrefix = partPre,
                PartStartNumber = partStart,
                AssemblyPrefix = asmPre,
                AssemblyStartNumber = asmStart,
                Name = name,
                Class = cls,
                PlanePosition = plane,
                DepthPosition = depth,
                Rotation = rot,
                Role = role,
                TreadIndex = treadIndex,
                FlightIndex = flightIndex,
                FlightDir = flightDir,
                AssemblyGroup = groupId,
                IsGroupMainPart = isMain,
                ParentAssemblyGroup = parentGroup,
                ConnectAsSubAssembly = asSubAssembly,
                ConnectAsSiteWeld = asSiteWeld
            };
        }
    }

    /// <summary>
    /// U bukumlu sac basamak (Tekla v19-2026 tam uyumlu PolyBeam + doner basamaklar icin ContourPlate).
    /// </summary>
    public class UBentTreadGenerator : ITreadGenerator
    {
        public void Generate(StairParameters p, StairLayoutPlan plan, StairGeometryResult res)
        {
            double t = p.UBentThickness > 0 ? p.UBentThickness : 1.0;
            double hf = p.UBentFrontLip > 0 ? p.UBentFrontLip : 1.0;
            double hb = p.UBentBackLip > 0 ? p.UBentBackLip : 1.0;
            // Kose radyusu eklenmez (keskin bukum)
            double bendR = 0.0;

            string treadName = string.IsNullOrEmpty(p.TreadName) ? "BASAMAK" : p.TreadName;
            string partPre = string.IsNullOrEmpty(p.TreadPartPrefix) ? "B" : p.TreadPartPrefix;
            int partNo = p.TreadPartStart > 0 ? p.TreadPartStart : 1;
            string asmPre = string.IsNullOrEmpty(p.TreadAsmPrefix) ? "BSM" : p.TreadAsmPrefix;
            int asmNo = p.TreadAsmStart > 0 ? p.TreadAsmStart : 1;

            // 1) Duz kol basamaklari: U kesitli PolyBeam (PL<t>*<W>, 4 nokta, keskin kose)
            // Tekla PolyBeam dikey ilk segmentte (+Z):
            //   XZ duzlemindeki kollarda (|DirX.X|>0.5) genisligin Y boyunca uzanmasi icin Rotation = Front (90°),
            //   YZ duzlemindeki kollarda (|DirX.Y|>0.5) genisligin X boyunca uzanmasi icin Rotation = Top (0°).
            string asmParent; bool asmSub, asmSite;
            FramedTreadGenerator.ResolveParentLink(p.TreadAssemblyMode, out asmParent, out asmSub, out asmSite);
            double sideGap = Math.Max(0.0, p.TreadSideGap);
            foreach (FlightSegment fl in plan.Flights)
            {
                double wEff = Math.Max(20.0, fl.Width - 2.0 * sideGap);
                string profile = string.Format(System.Globalization.CultureInfo.InvariantCulture, "PL{0:0.##}*{1:0.##}", t, wEff);
                ProfileRotation pbRot = Math.Abs(fl.DirX.X) > 0.5 ? ProfileRotation.Front : ProfileRotation.Top;
                for (int i = 0; i < fl.TreadCount; i++)
                {
                    int gIdx = fl.FirstGlobalStepIndex + i;
                    string groupId = "TREAD_" + (gIdx + 1);
                    double zTop = (i + 1) * fl.RiserHeight - t / 2.0;
                    double xFront = i * fl.Going - p.TreadNosing + t / 2.0;
                    double xBack = (i + 1) * fl.Going - t / 2.0;

                    var pb = new PolyBeamSpec
                    {
                        Profile = profile,
                        Material = p.TreadMaterial,
                        Name = treadName,
                        PartPrefix = partPre,
                        PartStartNumber = partNo,
                        AssemblyPrefix = asmPre,
                        AssemblyStartNumber = asmNo,
                        Class = p.TreadClass,
                        PlanePosition = BeamPlane.Middle,
                        DepthPosition = BeamDepth.Middle,
                        Rotation = pbRot,
                        AssemblyGroup = groupId,
                        IsGroupMainPart = true,
                        ParentAssemblyGroup = asmParent,
                        ConnectAsSubAssembly = asmSub,
                        ConnectAsSiteWeld = asmSite
                    };
                    pb.Points.Add(new PolyBeamPointSpec(fl.ToWorld(xFront, 0, zTop - hf), 0));
                    pb.Points.Add(new PolyBeamPointSpec(fl.ToWorld(xFront, 0, zTop), bendR));
                    pb.Points.Add(new PolyBeamPointSpec(fl.ToWorld(xBack, 0, zTop), bendR));
                    pb.Points.Add(new PolyBeamPointSpec(fl.ToWorld(xBack, 0, zTop - hb), 0));
                    res.PolyBeams.Add(pb);
                }
            }

            // 2) Doner basamaklar (90° Winder): ust basma saci + on kivrim saci (Sub-Assembly)
            foreach (WinderStep ws in plan.Winders)
            {
                string groupId = "TREAD_" + (ws.GlobalStepIndex + 1);
                res.Plates.Add(new ContourPlateSpec
                {
                    Points = new List<Point3>(ws.Polygon),
                    Thickness = t,
                    Material = p.TreadMaterial,
                    Name = treadName,
                    PartPrefix = partPre,
                    PartStartNumber = partNo,
                    AssemblyPrefix = asmPre,
                    AssemblyStartNumber = asmNo,
                    Class = p.TreadClass,
                    DepthPosition = BeamDepth.Behind,
                    AssemblyGroup = groupId,
                    IsGroupMainPart = true,
                    ParentAssemblyGroup = asmParent,
                    ConnectAsSubAssembly = asmSub,
                    ConnectAsSiteWeld = asmSite
                });
                if (ws.Polygon.Count >= 2)
                {
                    Point3 a = ws.Pivot, b = ws.FrontOuter;
                    res.Plates.Add(new ContourPlateSpec
                    {
                        Points = new List<Point3>
                        {
                            a, b,
                            new Point3(b.X, b.Y, b.Z - hf),
                            new Point3(a.X, a.Y, a.Z - hf)
                        },
                        Thickness = t,
                        Material = p.TreadMaterial,
                        Name = treadName,
                        PartPrefix = partPre,
                        PartStartNumber = partNo,
                        AssemblyPrefix = asmPre,
                        AssemblyStartNumber = asmNo,
                        Class = p.TreadClass,
                        DepthPosition = BeamDepth.Middle,
                        AssemblyGroup = groupId,
                        IsGroupMainPart = false
                    });
                }
            }
        }
    }
}
