using System;
using System.Collections.Generic;
using StairCore.Models;

namespace StairCore.Engines
{
    public class RiserResult
    {
        public double TotalRise;
        public int RiserCount;
        public double RiserHeight;
        public double FirstRiserExtra;
        public double FirstRiserHeight { get { return RiserHeight + FirstRiserExtra; } }
        public int TreadCount;
        public double ActualGoing;
        public double TotalRun;
        public double SlopeAngleDeg;
        public List<string> Warnings = new List<string>();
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
                ? RecommendRiserCount(r.TotalRise - p.FirstRiserExtra)
                : p.RiserCount;
            r.FirstRiserExtra = p.FirstRiserExtra;
            r.RiserHeight = (r.TotalRise - r.FirstRiserExtra) / r.RiserCount;
            r.TreadCount = p.IncludeTopTread ? r.RiserCount : r.RiserCount - 1;
            if (r.TreadCount < 1) r.TreadCount = 1;
            r.ActualGoing = ResolveGoing(p, r);
            r.TotalRun = r.TreadCount * r.ActualGoing;
            r.SlopeAngleDeg = Math.Atan2(r.RiserHeight, r.ActualGoing) * 180.0 / Math.PI;
            return r;
        }

        private static double ResolveGoing(StairParameters p, RiserResult r)
        {
            double entered = p.Going > 0 ? p.Going : 280.0;
            if (!p.AutoGoingFromSpan || p.PickedHorizontalSpan <= 100.0) return entered;

            double g;
            if (p.LayoutType == StairLayoutType.Straight)
                g = p.PickedHorizontalSpan / r.TreadCount;
            else if (p.LayoutType == StairLayoutType.StraightWithLanding)
                // Ara sahanlik bir basamagin yerini tutar ve kendi boyu kadar yer kaplar
                g = (p.PickedHorizontalSpan - Math.Max(1.0, p.LandingLength)) / Math.Max(1, r.TreadCount - 1);
            else
            {
                r.Warnings.Add("Dönüşlü tiplerde G iki nokta arasından hesaplanamaz; girilen G (" + entered.ToString("0.#") + " mm) kullanıldı.");
                return entered;
            }

            if (g < 50.0)
            {
                r.Warnings.Add("Seçilen iki nokta arası bu merdiven için çok kısa; girilen G (" + entered.ToString("0.#") + " mm) kullanıldı.");
                return entered;
            }
            if (g < 200.0 || g > 400.0)
                r.Warnings.Add("Mesafeden hesaplanan G = " + g.ToString("0.#") + " mm, alışılmış 200-400 mm aralığının dışında.");
            return g;
        }
    }
}
