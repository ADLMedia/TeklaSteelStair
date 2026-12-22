using System;
using System.Collections.Generic;
using StairCore.Math3D;
using StairCore.Models;

namespace StairCore.Engines.Railing
{
    /// <summary>
    /// 4 profesyonel dikme yerlesim modunu hesaplar:
    /// 0: Maks. araliga gore esit bolme (MaxSpacingEqual)
    /// 1: Her kol/sahanlikta sabit dikme adedi (FixedCountPerRun)
    /// 2: Her N basamakta bir dikme (EveryNTreads)
    /// 3: Tekla tipi manuel aralik listesi (ManualSpacingList — orn. "150 3*1100 150")
    /// </summary>
    internal static class RailingPostPlanner
    {
        public static List<PostPlacement> PlanPosts(StairParameters p, StairLayoutPlan plan, List<RailNode> chain)
        {
            var posts = new List<PostPlacement>();
            if (chain.Count < 2) return posts;

            double maxSpacing = Math.Max(50.0, p.RailingMaxPostSpacing);
            int fixedCount = Math.Max(2, p.RailingFixedPostCount);
            int everyN = Math.Max(1, p.RailingPostEveryNTreads);
            List<double> manualList = (p.RailingPostSpacingMode == RailingPostSpacingMode.ManualSpacingList)
                ? RailingHelpers.ParseTeklaNumberList(p.RailingPostSpacingList)
                : null;

            double flightH = p.RailingFlightHeight > 100.0 ? p.RailingFlightHeight : 950.0;
            double landH = (p.RailingTransitionMode == RailingTransitionMode.UniformHeight)
                ? flightH
                : (p.RailingLandingHeight > 100.0 ? p.RailingLandingHeight : 1100.0);

            for (int i = 0; i < chain.Count - 1; i++)
            {
                RailNode a = chain[i];
                RailNode b = chain[i + 1];
                double dx = b.BasePt.X - a.BasePt.X;
                double dy = b.BasePt.Y - a.BasePt.Y;
                double dz = b.BasePt.Z - a.BasePt.Z;
                double hLen = Math.Sqrt(dx * dx + dy * dy);
                if (hLen < 5.0) continue;

                bool isLand = a.IsLanding && b.IsLanding && Math.Abs(dz) < 1.0;
                Vector3 tang = new Vector3(dx, dy, dz).Normalized();
                double slope = dz / hLen;

                var tValues = ComputeSegmentFractions(p, plan, a, b, hLen, isLand, maxSpacing, fixedCount, everyN, manualList);
                for (int k = 0; k < tValues.Count; k++)
                {
                    double t = tValues[k];
                    Point3 basePt = new Point3(a.BasePt.X + t * dx, a.BasePt.Y + t * dy, a.BasePt.Z + t * dz);

                    // Ayni noktada (kose/gecis) < 40 mm mesafedeki cift dikmeyi birlestir
                    if (posts.Count > 0 && posts[posts.Count - 1].BasePt.DistanceTo(basePt) < 40.0)
                        continue;

                    double h;
                    if (isLand)
                        h = landH;
                    else if (p.RailingTransitionMode == RailingTransitionMode.UniformHeight)
                        h = flightH;
                    else
                        h = flightH;

                    Point3 topPt = new Point3(basePt.X, basePt.Y, basePt.Z + h);
                    posts.Add(new PostPlacement
                    {
                        BasePt = basePt,
                        TopPt = topPt,
                        IsLanding = isLand,
                        OutNormal = a.OutNormal,
                        TangentDir = tang,
                        Slope = slope,
                        SegmentIndex = i
                    });
                }
            }

            return posts;
        }

        private static List<double> ComputeSegmentFractions(
            StairParameters p, StairLayoutPlan plan, RailNode a, RailNode b, double hLen, bool isLand,
            double maxSpacing, int fixedCount, int everyN, List<double> manualList)
        {
            var ts = new List<double>();

            if (p.RailingPostSpacingMode == RailingPostSpacingMode.FixedCountPerRun)
            {
                int spans = Math.Max(1, fixedCount - 1);
                for (int k = 0; k <= spans; k++)
                    ts.Add((double)k / spans);
                return ts;
            }

            if (p.RailingPostSpacingMode == RailingPostSpacingMode.EveryNTreads && !isLand)
            {
                double going = plan.RiserInfo != null && plan.RiserInfo.ActualGoing > 10.0
                    ? plan.RiserInfo.ActualGoing
                    : Math.Max(100.0, p.Going);
                double stepPitch = going * everyN;
                ts.Add(0.0);
                double d = stepPitch;
                while (d < hLen - going * 0.4)
                {
                    ts.Add(d / hLen);
                    d += stepPitch;
                }
                ts.Add(1.0);
                return ts;
            }

            if (p.RailingPostSpacingMode == RailingPostSpacingMode.ManualSpacingList && manualList != null && manualList.Count > 0)
            {
                ts.Add(0.0);
                double acc = 0.0;
                for (int i = 0; i < manualList.Count; i++)
                {
                    double step = manualList[i];
                    if (step <= 1.0) continue;
                    acc += step;
                    if (acc < hLen - 15.0)
                        ts.Add(acc / hLen);
                    else
                        break;
                }
                ts.Add(1.0);
                return ts;
            }

            // Varsayilan: MaxSpacingEqual
            int eqSpans = Math.Max(1, (int)Math.Ceiling(hLen / maxSpacing));
            for (int k = 0; k <= eqSpans; k++)
                ts.Add((double)k / eqSpans);
            return ts;
        }
    }
}
