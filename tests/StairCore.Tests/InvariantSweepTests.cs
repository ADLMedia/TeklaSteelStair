using System;
using System.Collections.Generic;
using System.Linq;
using StairCore.Engines;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;
using Xunit;

namespace StairCore.Tests
{
    /// <summary>
    /// Rules every stair must obey, whatever the settings: unique part tags, holes inside the plate that owns them,
    /// clean plate outlines, treads at the right level, stringers parallel to the flight.
    /// </summary>
    public class InvariantSweepTests
    {
        private static IEnumerable<StairParameters> Cases()
        {
            foreach (StairLayoutType layout in Enum.GetValues(typeof(StairLayoutType)))
            foreach (StringerType stringer in Enum.GetValues(typeof(StringerType)))
            foreach (bool topLanding in new[] { false, true })
            foreach (bool topTread in new[] { false, true })
            foreach (int v in Enumerable.Range(0, 6))
            {
                var p = new StairParameters
                {
                    LayoutType = layout, StringerType = stringer, TopLandingEnabled = topLanding, IncludeTopTread = topTread,
                    TopLandingLength = 1000, PickedVerticalRise = 3000,
                    PlateStartStyle = (PlateStartEndStyle)v, PlateEndStyle = (PlateTopEndStyle)v,
                    StringerBottomConn = (StringerBottomConnType)(v % 4), StringerTopConn = (StringerTopConnType)((v + 1) % 4),
                    SupportType = (SupportType)(v % 2), TreadType = (TreadType)(v / 3), TreadNosing = v == 2 ? 30 : 0,
                    ColumnMode = ColumnPlacementMode.Both, ColumnBasePlateEnabled = true,
                    RailingLeftConfig = RailingSideConfig.FullGuardrail, RailingRightConfig = RailingSideConfig.FullGuardrail,
                    RailingInfill = (RailingInfillType)v, RailingMountType = (RailingMountType)v,
                    RailingBoltMode = BoltCreationMode.HolesOnly
                };
                yield return p;
            }
        }

        private static string Id(StairParameters p)
        {
            return p.LayoutType + "/" + p.StringerType + (p.TopLandingEnabled ? "/topLanding" : "") + (p.IncludeTopTread ? "/topTread" : "") + "/v" + (int)p.PlateStartStyle;
        }

        private static void Sweep(Func<StairParameters, StairGeometryResult, IEnumerable<string>> check)
        {
            var bad = new List<string>();
            foreach (StairParameters p in Cases())
            {
                StairGeometryResult r = StairGeometryEngine.Build(p);
                Assert.True(r.Success, Id(p) + ": " + string.Join("; ", r.Errors));
                bad.AddRange(check(p, r).Select(x => Id(p) + ": " + x));
            }
            Assert.True(bad.Count == 0, bad.Count + " violations\n" + string.Join("\n",
                bad.GroupBy(b => b.Substring(b.IndexOf(": ") + 2).Split('=')[0]).SelectMany(g => g.Take(12).Concat(new[] { "   ... " + g.Count() + " x " + g.Key }))));
        }

        [Fact]
        public void PartTags_AreUnique()
        {
            Sweep((p, r) => r.Beams.Select(b => b.PartTag).Concat(r.Plates.Select(b => b.PartTag))
                .Where(t => !string.IsNullOrEmpty(t)).GroupBy(t => t).Where(g => g.Count() > 1).Select(g => "duplicate tag=" + g.Key));
        }

        [Fact]
        public void Holes_LieOnThePlateThatOwnsThem()
        {
            Sweep((p, r) => HoleProblems(r));
        }

        private static IEnumerable<string> HoleProblems(StairGeometryResult r)
        {
            // Same rule as TeklaModelBuilder: the last part with a tag wins
            var plates = new Dictionary<string, ContourPlateSpec>();
            foreach (ContourPlateSpec pl in r.Plates) if (!string.IsNullOrEmpty(pl.PartTag)) plates[pl.PartTag] = pl;
            foreach (BoltSpec b in r.Bolts)
            {
                ContourPlateSpec pl;
                if (b.PrimaryPartTag == null || !plates.TryGetValue(b.PrimaryPartTag, out pl)) continue;
                var c = new Point3(pl.Points.Average(q => q.X), pl.Points.Average(q => q.Y), pl.Points.Average(q => q.Z));
                if (c.DistanceTo(b.FirstPosition) > 20) yield return "bolt group off its plate=" + b.PrimaryPartTag + " " + c.DistanceTo(b.FirstPosition).ToString("0");
            }
        }

        [Fact]
        public void PlateOutlines_AreSimpleAndFlat()
        {
            Sweep((p, r) => r.Plates.SelectMany(OutlineProblems));
        }

        private static IEnumerable<string> OutlineProblems(ContourPlateSpec pl)
        {
            var pts = new List<Point3>();
            foreach (Point3 q in pl.Points) if (pts.Count == 0 || pts[pts.Count - 1].DistanceTo(q) >= 0.5) pts.Add(q);
            if (pts.Count > 1 && pts[0].DistanceTo(pts[pts.Count - 1]) < 0.5) pts.RemoveAt(pts.Count - 1);
            if (pts.Count < 3) { yield return "degenerate outline=" + pl.Name + pl.PartTag; yield break; }

            var n = new Vector3(0, 0, 0);
            for (int i = 0; i < pts.Count; i++) n = n + Vector3.Cross(pts[i] - pts[0], pts[(i + 1) % pts.Count] - pts[0]);
            if (n.Length < 200) { yield return "no area=" + pl.Name + pl.PartTag; yield break; }
            n = n.Normalized();
            if (pts.Any(q => Math.Abs(Dot(q - pts[0], n)) > 0.5)) yield return "not flat=" + pl.Name + pl.PartTag;

            Vector3 u = (pts[1] - pts[0]).Normalized(), w = Vector3.Cross(n, u);
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 e1 = (pts[(i + 1) % pts.Count] - pts[i]).Normalized(), e2 = (pts[(i + 2) % pts.Count] - pts[(i + 1) % pts.Count]).Normalized();
                if (Dot(e1, e2) < -0.9999) { yield return "zero-width spike=" + pl.Name + pl.PartTag; yield break; }
            }
            var xy = pts.Select(q => new[] { Dot(q - pts[0], u), Dot(q - pts[0], w) }).ToList();
            for (int i = 0; i < xy.Count; i++)
                for (int j = i + 2; j < xy.Count; j++)
                {
                    if (i == 0 && j == xy.Count - 1) continue;
                    if (Cross(xy[i], xy[(i + 1) % xy.Count], xy[j], xy[(j + 1) % xy.Count]))
                    {
                        yield return "self-crossing outline=" + pl.Name + " " + pl.PartTag;
                        yield break;
                    }
                }
        }

        private static double Dot(Vector3 a, Vector3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }

        private static double Side(double[] a, double[] b, double[] c) { return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]); }

        private static bool Cross(double[] a, double[] b, double[] c, double[] d)
        {
            const double e = 1.0;
            double s1 = Side(a, b, c), s2 = Side(a, b, d), s3 = Side(c, d, a), s4 = Side(c, d, b);
            return ((s1 > e && s2 < -e) || (s1 < -e && s2 > e)) && ((s3 > e && s4 < -e) || (s3 < -e && s4 > e));
        }

        [Fact]
        public void FlightStringers_FollowTheSlope()
        {
            Sweep((p, r) =>
            {
                if (p.StringerType > StringerType.Dualcoque || p.LayoutType >= StairLayoutType.Turn90Winder3Right && p.LayoutType <= StairLayoutType.Turn90Winder4Left)
                    return new string[0];
                double want = r.RiserHeight / r.ActualGoing;
                // Sloped members longer than one step carry treads and must be parallel to the flight
                return r.Beams.Where(b => b.Role == BeamRole.Stringer).Select(b => b.End - b.Start)
                    .Select(d => new { S = Math.Abs(d.Z) / Math.Max(1e-6, Math.Sqrt(d.X * d.X + d.Y * d.Y)), L = d.Length - 760 })
                    .Where(x => x.S > 0.02 && x.L > r.ActualGoing * 1.5 && Math.Abs(x.S - want) > 0.005)
                    .Select(x => "stringer slope off=" + x.S.ToString("0.000") + " want " + want.ToString("0.000"));
            });
        }

        [Fact]
        public void Handrails_FollowTheSlope()
        {
            Sweep((p, r) =>
            {
                // Turning layouts: the inner corner has no room to follow the pitch line; the outer side is covered by the height test
                if (p.LayoutType != StairLayoutType.Straight && p.LayoutType != StairLayoutType.StraightWithLanding) return new string[0];
                double want = r.RiserHeight / r.ActualGoing;
                return r.Beams.Where(b => b.Role == BeamRole.RailingHandrail).Select(b => b.End - b.Start)
                    .Select(d => new { S = Math.Abs(d.Z) / Math.Max(1e-6, Math.Sqrt(d.X * d.X + d.Y * d.Y)), L = d.Length })
                    .Where(x => x.S > 0.02 && x.S < 5 && x.L > r.ActualGoing * 1.5 && Math.Abs(x.S - want) > 0.02)
                    .Select(x => "handrail slope off=" + x.S.ToString("0.000") + " want " + want.ToString("0.000"));
            });
        }

        [Fact]
        public void Handrail_KeepsItsHeightOverEveryNosing()
        {
            foreach (StairLayoutType layout in new[] { StairLayoutType.Straight, StairLayoutType.StraightWithLanding, StairLayoutType.Turn90LandingLeft, StairLayoutType.Turn90LandingRight, StairLayoutType.Turn180LandingLeft, StairLayoutType.Turn180LandingRight })
                foreach (bool topTread in new[] { false, true })
                    foreach (bool topLanding in new[] { false, true })
                        foreach (RailingTransitionMode mode in Enum.GetValues(typeof(RailingTransitionMode)))
                        {
                            var p = new StairParameters { LayoutType = layout, IncludeTopTread = topTread, TopLandingEnabled = topLanding, TopLandingLength = 1000, PickedVerticalRise = 3000, RailingTransitionMode = mode, RailingStartOffset = 0, RailingEndOffset = 0 };
                            // Outer side: right hand side on left turns
                            bool left = layout == StairLayoutType.Turn90LandingLeft || layout == StairLayoutType.Turn180LandingLeft;
                            if (left) p.RailingRightConfig = RailingSideConfig.FullGuardrail; else p.RailingLeftConfig = RailingSideConfig.FullGuardrail;
                            StairGeometryResult r = StairGeometryEngine.Build(p);
                            StairLayoutPlan plan = LayoutEngine.Compute(p, RiserCalculator.Calculate(p));
                            var rails = r.Beams.Where(b => b.Role == BeamRole.RailingHandrail).ToList();
                            foreach (FlightSegment fl in plan.Flights)
                                for (int i = 0; i < fl.TreadCount; i++)
                                {
                                    Point3 n = fl.ToWorld(i * fl.Going, 0, (i + 1) * fl.RiserHeight);
                                    double best = double.MaxValue;
                                    foreach (BeamSpec b in rails)
                                    {
                                        Point3 s0 = b.StartFitting != null ? b.StartFitting.Origin : b.Start, s1 = b.EndFitting != null ? b.EndFitting.Origin : b.End;
                                        Vector3 d = s1 - s0;
                                        double along = d.X * fl.DirX.X + d.Y * fl.DirX.Y;
                                        if (Math.Abs(along) < 1) continue;
                                        double t = ((n.X - s0.X) * fl.DirX.X + (n.Y - s0.Y) * fl.DirX.Y) / along;
                                        double lat = Math.Abs((s0.X - n.X) * fl.DirY.X + (s0.Y - n.Y) * fl.DirY.Y);
                                        if (t < 0 || t > 1 || lat > p.StairWidth * 0.6) continue;
                                        double h = s0.Z + d.Z * t - n.Z;
                                        if (h > 0) best = Math.Min(best, h);
                                    }
                                    if (best == double.MaxValue) continue;
                                    Assert.True(best > 950 - 25, layout + " " + mode + " topTread=" + topTread + " topLanding=" + topLanding + " flight " + fl.Index + " step " + i + ": rail only " + best.ToString("0") + " mm above the nosing");
                                }
                        }
        }

        [Theory]
        [InlineData(StairLayoutType.Turn180LandingLeft)]
        [InlineData(StairLayoutType.Turn180LandingRight)]
        public void OpenLandingBack_DoesNotBlockTheWalkway(StairLayoutType layout)
        {
            var p = new StairParameters { LayoutType = layout, RailingLandingBack = false, RailingLeftConfig = RailingSideConfig.FullGuardrail, RailingRightConfig = RailingSideConfig.FullGuardrail };
            StairGeometryResult r = StairGeometryEngine.Build(p);
            // No handrail may cross the middle of either flight
            foreach (BeamSpec b in r.Beams.Where(x => x.Role == BeamRole.RailingHandrail))
                foreach (double y in new[] { 0.0, layout == StairLayoutType.Turn180LandingLeft ? p.StairWidth + p.FlightGap : -p.StairWidth - p.FlightGap })
                    Assert.False(Math.Min(b.Start.Y, b.End.Y) < y - 100 && Math.Max(b.Start.Y, b.End.Y) > y + 100, "rail across flight centre y=" + y);
        }

        [Theory]
        [InlineData(SupportType.ProfilePedestal)]
        [InlineData(SupportType.SeatGussetPlate)]
        public void Supports_ReachTheStringer_WhenLandingFrameIsDeep(SupportType support)
        {
            foreach (StairLayoutType layout in new[] { StairLayoutType.Straight, StairLayoutType.StraightWithLanding, StairLayoutType.Turn180LandingLeft, StairLayoutType.Turn90LandingRight })
            {
                var p = new StairParameters { LayoutType = layout, StringerType = StringerType.Monocoque, SupportType = support, PickedVerticalRise = 1950, AutoRiserCount = false, RiserCount = 15, TopLandingEnabled = true, TopLandingLength = 1000, LandingFrameProfile = "PL10*300", TopLandingFrameProfile = "PL10*300" };
                StairGeometryResult r = StairGeometryEngine.Build(p);
                var str = r.Beams.Where(b => b.Role == BeamRole.Stringer).ToList();
                var feet = support == SupportType.ProfilePedestal
                    ? r.Beams.Where(b => b.Role == BeamRole.Pedestal).Select(b => b.StartFitting.Origin).ToList()
                    : r.Plates.Where(x => x.DetailedPoints != null && x.DetailedPoints.Count > 0).Select(x => x.Points[0]).ToList();
                Assert.NotEmpty(feet);
                foreach (Point3 f in feet.Where(q => q.Z > 1))
                    Assert.True(str.Min(b => DistToLine(f, b.Start, b.End)) < 1.0, layout + ": support foot at " + f.X + "," + f.Y + "," + f.Z + " is off the stringer");
            }
        }

        private static double DistToLine(Point3 p, Point3 a, Point3 b)
        {
            Vector3 d = b - a, v = p - a;
            double t = Math.Max(0, Math.Min(1, Dot(v, d) / Dot(d, d)));
            return p.DistanceTo(new Point3(a.X + d.X * t, a.Y + d.Y * t, a.Z + d.Z * t));
        }

        [Fact]
        public void ShallowSteps_KeepFlightStringersParallel()
        {
            foreach (StairLayoutType layout in new[] { StairLayoutType.Straight, StairLayoutType.StraightWithLanding, StairLayoutType.Turn180LandingLeft })
            {
                var p = new StairParameters { LayoutType = layout, PickedVerticalRise = 1300, AutoRiserCount = false, RiserCount = 10, TopLandingEnabled = true, TopLandingLength = 1000 };
                StairGeometryResult r = StairGeometryEngine.Build(p);
                Vector3 d = r.Beams.Where(b => b.Role == BeamRole.Stringer).Select(b => b.End - b.Start).OrderByDescending(x => Math.Abs(x.Z)).First();
                Assert.Equal(130.0 / 280.0, Math.Abs(d.Z) / Math.Sqrt(d.X * d.X + d.Y * d.Y), 3);
            }
        }

        [Fact]
        public void EveryRiser_HasTheSameHeight()
        {
            var bad = new List<string>();
            foreach (StairLayoutType layout in Enum.GetValues(typeof(StairLayoutType)))
                foreach (bool topTread in new[] { false, true })
                    foreach (int first in new[] { 2, 5, 9 })
                    {
                        var p = new StairParameters { LayoutType = layout, IncludeTopTread = topTread, FirstFlightRisers = first, AutoRiserCount = false, RiserCount = 17, PickedVerticalRise = 17 * 170.0 };
                        StairLayoutPlan plan = LayoutEngine.Compute(p, RiserCalculator.Calculate(p));
                        var z = plan.Flights.SelectMany(f => Enumerable.Range(1, f.TreadCount).Select(i => f.Origin.Z + i * f.RiserHeight))
                            .Concat(plan.Winders.Select(w => w.TopZ)).ToList();
                        if (plan.Landing != null) z.Add(plan.Landing.Elevation);
                        string got = string.Join(" ", z.Select(v => (int)Math.Round(v / 170.0)).OrderBy(v => v));
                        string want = string.Join(" ", Enumerable.Range(1, topTread ? 17 : 16));
                        if (got != want) bad.Add(layout + " top=" + topTread + " first=" + first + ": " + got);
                    }
            Assert.True(bad.Count == 0, string.Join("\n", bad));
        }

        [Fact]
        public void LowRiserCounts_NeverExceedTheRise()
        {
            var bad = new List<string>();
            foreach (StairLayoutType layout in Enum.GetValues(typeof(StairLayoutType)))
                for (int n = 2; n <= 8; n++)
                {
                    var p = new StairParameters { LayoutType = layout, AutoRiserCount = false, RiserCount = n, PickedVerticalRise = n * 170.0 };
                    StairGeometryResult r = StairGeometryEngine.Build(p);
                    if (!r.Success) continue; // refused with a message: fine
                    double top = r.Beams.Where(b => b.Role == BeamRole.TreadFront || b.Role == BeamRole.Generic && b.TreadIndex >= 0).Max(b => b.Start.Z);
                    if (top > (n - 1) * 170.0 + 1) bad.Add(layout + " n=" + n + " top=" + top + " rise=" + n * 170);
                }
            Assert.True(bad.Count == 0, string.Join("\n", bad));
        }

        [Theory]
        [InlineData(StairLayoutType.Turn90Winder3Right)]
        [InlineData(StairLayoutType.Turn90Winder3Left)]
        [InlineData(StairLayoutType.Turn90Winder4Right)]
        [InlineData(StairLayoutType.Turn90Winder4Left)]
        public void Winder_RadialStiffenersAndBentLip(StairLayoutType layout)
        {
            var p = new StairParameters { LayoutType = layout, WinderStiffDir = StiffenerDirection.Radial, TreadStiffenerCount = 2 };
            StairGeometryResult r = StairGeometryEngine.Build(p);
            foreach (var g in r.Beams.Where(b => b.Role == BeamRole.Generic && b.Name == p.TreadStiffenerName).GroupBy(b => b.TreadIndex))
            {
                Assert.Equal(2, g.Count());
                Assert.True(g.First().End.DistanceTo(g.Last().End) > 20, "stiffeners on top of each other in tread " + g.Key);
            }

            p.TreadType = TreadType.UBentPlate;
            r = StairGeometryEngine.Build(p);
            int turn = layout == StairLayoutType.Turn90Winder3Left || layout == StairLayoutType.Turn90Winder4Left ? 1 : -1;
            var first = r.Plates.Where(x => x.Name == p.TreadName).ToList()[1]; // lip of the first winder tread
            // Its front edge is the entry line of the corner: constant X
            Assert.Equal(first.Points[0].X, first.Points[1].X, 1);
            Assert.Equal(1000.0, first.Points[0].DistanceTo(first.Points[1]), 1);
            Assert.Equal(280.0 * 4, first.Points[0].X, 1);
        }

        [Theory]
        [InlineData("62,5", 62.5)]
        [InlineData("62.5", 62.5)]
        [InlineData("60,100", 160.0)]
        [InlineData("2*62,5", 125.0)]
        [InlineData("60 100 60", 220.0)]
        public void BoltSpacing_DecimalComma(string spec, double span)
        {
            List<double> c = BoltGridHelper.ParseSpacings(spec);
            Assert.Equal(span, c[c.Count - 1] - c[0], 3);
        }

        [Fact]
        public void AutoGoing_StraightWithLanding_EndsAtTheSecondPoint()
        {
            var p = new StairParameters { LayoutType = StairLayoutType.StraightWithLanding, AutoGoingFromSpan = true, PickedHorizontalSpan = 5500 };
            StairGeometryResult r = StairGeometryEngine.Build(p);
            Assert.Equal(5500.0, r.TopEndPoint.X, 1);
        }
    }
}
