using System;
using StairCore.Models;

namespace StairCore.Engines
{
    public class RiserResult
    {
        public double TotalRise;
        public int RiserCount;
        public double RiserHeight;
        public int TreadCount;
        public double ActualGoing;
        public double TotalRun;
        public double SlopeAngleDeg;
    }

    public static class RiserCalculator
    {
        public const double IdealRiserHeightMm = 175.0;

        /// <summary>Ergonomik hedef (h ≈ 175 mm) icin tavsiye edilen riht adedi.</summary>
        public static int RecommendRiserCount(double totalRiseMm)
        {
            if (totalRiseMm <= 0) return 2;
            int n = (int)Math.Round(totalRiseMm / IdealRiserHeightMm, MidpointRounding.AwayFromZero);
            return n < 2 ? 2 : n;
        }

        public static RiserResult Calculate(StairParameters p)
        {
            var r = new RiserResult();
            r.TotalRise = p.UseCustomElevations ? p.EndElevation - p.StartElevation : p.PickedVerticalRise;
            r.RiserCount = (p.AutoRiserCount || p.RiserCount < 2)
                ? RecommendRiserCount(r.TotalRise)
                : p.RiserCount;
            r.RiserHeight = r.TotalRise / r.RiserCount;
            r.TreadCount = p.IncludeTopTread ? r.RiserCount : r.RiserCount - 1;
            if (r.TreadCount < 1) r.TreadCount = 1;
            r.ActualGoing = (p.AutoGoingFromSpan && p.PickedHorizontalSpan > 100.0)
                ? p.PickedHorizontalSpan / r.TreadCount
                : p.Going;
            r.TotalRun = r.TreadCount * r.ActualGoing;
            r.SlopeAngleDeg = Math.Atan2(r.RiserHeight, r.ActualGoing) * 180.0 / Math.PI;
            return r;
        }
    }
}
