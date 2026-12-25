using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;

namespace StairCore.Engines
{
    public static class StairGeometryEngine
    {
        public static StairGeometryResult Build(StairParameters p)
        {
            var res = new StairGeometryResult();
            foreach (string e in p.Validate()) res.Errors.Add(e);
            if (!res.Success) return res;

            RiserResult r = RiserCalculator.Calculate(p);
            int minRisers = LayoutEngine.MinRiserCount(p.LayoutType);
            if (r.RiserCount < minRisers)
            {
                res.Errors.Add("Bu merdiven tipi için en az " + minRisers + " rıht gerekir (şu an " + r.RiserCount + "). Rıht adedini artırın veya düz merdiven seçin.");
                return res;
            }
            StairLayoutPlan plan = LayoutEngine.Compute(p, r);
            res.Warnings.AddRange(r.Warnings);
            if (p.LayoutType != StairLayoutType.Straight)
            {
                int first = plan.Landing != null ? plan.Flights[0].RiserCount : (int)System.Math.Round((plan.Winders[0].TopZ - r.FirstRiserExtra) / r.RiserHeight);
                if (first != p.FirstFlightRisers)
                    res.Warnings.Add("İlk koldaki rıht adedi " + p.FirstFlightRisers + " olamadı, " + first + " kullanıldı.");
            }

            res.TotalRise = r.TotalRise;
            res.RiserCount = r.RiserCount;
            res.RiserHeight = r.RiserHeight;
            res.FirstRiserHeight = r.FirstRiserHeight;
            res.ActualGoing = r.ActualGoing;
            res.TotalRun = r.TotalRun;
            res.SlopeAngleDeg = r.SlopeAngleDeg;
            res.TreadCount = plan.TotalTreads;

            ITreadGenerator treadGen = (p.TreadType == TreadType.UBentPlate)
                ? (ITreadGenerator)new UBentTreadGenerator()
                : new FramedTreadGenerator();

            res.SupportZGap = p.SupportZGap;
            if (plan.TopLanding != null)
                res.TopEndPoint = new Point3(plan.TopLanding.ExitCenter.X, plan.TopLanding.ExitCenter.Y, r.TotalRise);
            else if (plan.Flights.Count > 0)
            {
                var topFl = plan.Flights[plan.Flights.Count - 1];
                var endXY = topFl.ToWorld(topFl.RunLength, 0, 0);
                res.TopEndPoint = new Point3(endXY.X, endXY.Y, r.TotalRise);
            }
            else
                res.TopEndPoint = new Point3(0, 0, r.TotalRise);

            treadGen.Generate(p, plan, res);
            LandingGenerator.Generate(p, plan, res);
            StringerEngine.Generate(p, plan, res);
            if (p.RailingSide != RailingSideMode.None || p.RailingLeftConfig != RailingSideConfig.None || p.RailingRightConfig != RailingSideConfig.None)
                RailingEngine.Generate(p, plan, res);
            return res;
        }
    }
}
