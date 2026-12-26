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
    /// <summary>Measures the finished parts: posts must touch what carries them, stay out of the steps and meet the handrail.</summary>
    public class RailingContactTests
    {
        private class Box { public double[] Lo, Hi; public string Name; public double Vol(Box o, int a) { return Math.Min(Hi[a], o.Hi[a]) - Math.Max(Lo[a], o.Lo[a]); } }

        private static IEnumerable<StairParameters> Cases()
        {
            foreach (StairLayoutType layout in Enum.GetValues(typeof(StairLayoutType)))
                foreach (StringerType str in Enum.GetValues(typeof(StringerType)))
                    foreach (RailingMountType mount in Enum.GetValues(typeof(RailingMountType)))
                        for (int v = 0; v < 6; v++)
                            yield return new StairParameters
                            {
                                LayoutType = layout, StringerType = str, RailingMountType = mount, PickedVerticalRise = 3000,
                                StringerProfile = v % 2 == 0 ? "P200*100*4" : "UPN200",
                                RailingLeftConfig = RailingSideConfig.FullGuardrail, RailingRightConfig = RailingSideConfig.FullGuardrail,
                                RailingInfill = (RailingInfillType)v, RailingTransitionMode = (RailingTransitionMode)(v % 3), FlightGap = v % 2 == 0 ? 100 : 600,
                                FirstFlightRisers = 8, LandingLength = 1200, TopLandingEnabled = v > 2, TopLandingLength = 1000, TreadNosing = v * 5,
                                FirstRiserExtra = v == 1 ? 100 : 0,
                                RailingRailMountStyle = (RailingRailMountStyle)(v % 4), RailingPostSpacingMode = (RailingPostSpacingMode)(v % 4), RailingPostSpacingList = "900 900",
                                RailingPostProfile = v == 4 ? "PL12*50" : "D42.4*3.2", RailingKickplateMode = (RailingKickplateMode)(v % 3), RailingGrabRailEnabled = v == 3
                            };
        }

        private static string Key(StairParameters p) { return p.LayoutType + "/" + p.StringerType + "/" + p.RailingMountType + "/" + p.RailingInfill + "/" + p.RailingTransitionMode; }

        private static void Sweep(Func<StairParameters, StairGeometryResult, IEnumerable<string>> check)
        {
            var bad = new List<string>(); int n = 0;
            System.Threading.Tasks.Parallel.ForEach(Cases(), p =>
            {
                StairGeometryResult r = StairGeometryEngine.Build(p);
                Assert.True(r.Success, Key(p) + string.Join(";", r.Errors));
                string s = check(p, r).FirstOrDefault();
                lock (bad) { n++; if (s != null) bad.Add(Key(p) + ": " + s); }
            });
            bad.Sort(StringComparer.Ordinal);
            Assert.True(bad.Count == 0, bad.Count + " of " + n + " stairs\n" + string.Join("\n", bad.Take(25)));
        }

        private static Box PostBox(BeamSpec b)
        {
            double h, w; ProfileDimensionParser.Parse(b.Profile, out h, out w);
            // CheckExtent = size along the rail, the rest is across
            double run = b.CheckExtent, lat = Math.Abs(run - h) < 0.1 ? w : h;
            double dx = Math.Abs(b.CheckDir.X) > 0.5 ? run : lat, dy = Math.Abs(b.CheckDir.X) > 0.5 ? lat : run;
            return new Box { Name = b.PartTag, Lo = new[] { b.Start.X - dx / 2, b.Start.Y - dy / 2, b.StartFitting.Origin.Z }, Hi = new[] { b.Start.X + dx / 2, b.Start.Y + dy / 2, b.EndFitting.Origin.Z } };
        }

        private static Box PlateBox(ContourPlateSpec pl)
        {
            var n = new Vector3(0, 0, 0);
            for (int i = 0; i < pl.Points.Count; i++) n = n + Vector3.Cross(pl.Points[i] - pl.Points[0], pl.Points[(i + 1) % pl.Points.Count] - pl.Points[0]);
            n = n.Normalized();
            if (Math.Abs(n.Z) > 0.9) n = new Vector3(0, 0, 1);
            double a = pl.DepthPosition == BeamDepth.Behind ? -pl.Thickness : pl.DepthPosition == BeamDepth.Front ? 0 : -pl.Thickness / 2, b = a + pl.Thickness;
            var q = pl.Points.SelectMany(p => new[] { p + n * a, p + n * b }).ToList();
            return new Box { Name = pl.PartTag ?? pl.Name, Lo = new[] { q.Min(t => t.X), q.Min(t => t.Y), q.Min(t => t.Z) }, Hi = new[] { q.Max(t => t.X), q.Max(t => t.Y), q.Max(t => t.Z) } };
        }

        private static Box FrameBox(BeamSpec b)
        {
            Vector3 d = (b.End - b.Start).Normalized();
            if (Math.Abs(d.Z) > 0.01 || Math.Min(Math.Abs(d.X), Math.Abs(d.Y)) > 0.01) return null; // skewed winder edges
            double h, w; ProfileDimensionParser.Parse(b.Profile, out h, out w);
            if (((int)b.Rotation & 1) == 1) { double t = h; h = w; w = t; }
            double c = b.PlanePosition == BeamPlane.Left ? w / 2 : b.PlanePosition == BeamPlane.Right ? -w / 2 : 0, z = b.DepthPosition == BeamDepth.Behind ? -h : -h / 2;
            Point3 s = b.Start + new Vector3(-d.Y, d.X, 0) * c, e = b.End + new Vector3(-d.Y, d.X, 0) * c;
            double ex = Math.Abs(d.X) > 0.5 ? 0 : w / 2, ey = Math.Abs(d.X) > 0.5 ? w / 2 : 0;
            return new Box { Name = b.Role + "", Lo = new[] { Math.Min(s.X, e.X) - ex, Math.Min(s.Y, e.Y) - ey, s.Z + z }, Hi = new[] { Math.Max(s.X, e.X) + ex, Math.Max(s.Y, e.Y) + ey, s.Z + z + h } };
        }

        private static Box ArmBox(BeamSpec b)
        {
            double h, w; ProfileDimensionParser.Parse(b.Profile, out h, out w);
            double side = b.CheckExtent, up = Math.Abs(side - w) < 0.1 ? h : w, ex = Math.Abs(b.CheckDir.X) * side / 2, ey = Math.Abs(b.CheckDir.Y) * side / 2;
            return new Box { Name = b.Name, Lo = new[] { Math.Min(b.Start.X, b.End.X) - ex, Math.Min(b.Start.Y, b.End.Y) - ey, b.Start.Z - up / 2 }, Hi = new[] { Math.Max(b.Start.X, b.End.X) + ex, Math.Max(b.Start.Y, b.End.Y) + ey, b.Start.Z + up / 2 } };
        }

        /// <summary>Stringers under the treads, 90-180 mm inside the edge: the case where the posts used to hang on two thin plates.</summary>
        private static IEnumerable<StairParameters> InsetCases()
        {
            foreach (StairLayoutType layout in Enum.GetValues(typeof(StairLayoutType)))
                foreach (string str in new[] { "IPE120", "IPE200", "HEA160", "P200*100*4" })
                    foreach (double inset in new[] { 110.0, 150.0, 180.0 })
                        foreach (string post in new[] { "P40*40*3", "D42.4*3.2", "P60*40*3", "PL12*50" })
                            foreach (TreadType tread in new[] { TreadType.FramedWithStiffeners, TreadType.UBentPlate })
                                foreach (RailingTransitionMode tr in Enum.GetValues(typeof(RailingTransitionMode)))
                                    yield return new StairParameters
                                    {
                                        LayoutType = layout, StringerType = StringerType.Dualcoque, SupportType = SupportType.SeatGussetPlate, StringerProfile = str, StringerEdgeOffset = inset, TreadType = tread,
                                        PickedVerticalRise = 4200, FirstFlightRisers = 8, LandingLength = 1200, FlightGap = 300, RailingLeftConfig = RailingSideConfig.FullGuardrail, RailingRightConfig = RailingSideConfig.FullGuardrail,
                                        RailingPostProfile = post, RailingTransitionMode = tr, RailingLandingHeight = 1050, RailingMaxPostSpacing = 1100
                                    };
        }

        private static string InsetKey(StairParameters p) { return p.LayoutType + "/" + p.StringerProfile + "/" + p.StringerEdgeOffset + "/" + p.RailingPostProfile + "/" + p.TreadType + "/" + p.RailingTransitionMode; }

        private static void InsetSweep(Func<StairParameters, StairGeometryResult, IEnumerable<string>> check)
        {
            var bad = new List<string>(); int n = 0;
            System.Threading.Tasks.Parallel.ForEach(InsetCases(), p =>
            {
                StairGeometryResult r = StairGeometryEngine.Build(p);
                string s = !r.Success ? string.Join(";", r.Errors) : check(p, r).FirstOrDefault();
                lock (bad) { n++; if (s != null) bad.Add(InsetKey(p) + ": " + s); }
            });
            bad.Sort(StringComparer.Ordinal);
            Assert.True(bad.Count == 0, bad.Count + " of " + n + " stairs\n" + string.Join("\n", bad.Take(25)));
        }

        [Fact]
        public void InsetStringer_CarriesEveryPostWithARealArm()
        {
            InsetSweep((p, r) =>
            {
                var res = r.Warnings.Where(w => w.Contains("bağlanacak parça")).ToList();
                double sh, sb, web, flange; bool rolled = ProfileDimensionParser.TryRolled(p.StringerProfile, out sh, out sb, out web, out flange);
                if (!rolled) { ProfileDimensionParser.Parse(p.StringerProfile, out sh, out sb); web = sb; }
                List<BeamSpec> stringers = r.Beams.Where(b => b.Role == BeamRole.Stringer).ToList();
                foreach (BeamSpec post in r.Beams.Where(b => b.Role == BeamRole.RailingPost))
                {
                    Box q = PostBox(post);
                    Vector3 across = new Vector3(-post.CheckDir.Y, post.CheckDir.X, 0);
                    var arms = r.Beams.Where(b => b.Name == "KORK_KOL").Select(b => new { b.Start, b.End, Box = ArmBox(b) })
                        .Concat(r.Plates.Where(x => x.Name.EndsWith("_KOL")).Select(x => new { Start = Mid(x.Points[0], x.Points[3]), End = Mid(x.Points[1], x.Points[2]), Box = PlateBox(x) }))
                        .Where(a => a.Box.Vol(q, 0) > -1 && a.Box.Vol(q, 1) > -1 && a.Box.Vol(q, 2) > -1).ToList();
                    if (arms.Count == 0) { res.Add(post.PartTag + " has no arm"); continue; }
                    if (Math.Abs(arms[0].Box.Lo[2] - q.Lo[2]) > 0.5) res.Add(post.PartTag + " does not end at its arm");
                    // The arm must meet the web (or the box wall), between the flanges
                    bool ok = stringers.Any(b =>
                    {
                        Vector3 d = b.End - b.Start; double hl = Math.Sqrt(d.X * d.X + d.Y * d.Y); if (hl < 1) return false;
                        Point3 s = arms[0].Start; double t = ((s.X - b.Start.X) * d.X + (s.Y - b.Start.Y) * d.Y) / hl / hl;
                        double off = Math.Abs((s.X - b.Start.X) * d.Y - (s.Y - b.Start.Y) * d.X) / hl;
                        if (t < -0.2 || t > 1.2 || Math.Abs(off - web / 2) > 0.5) return false;
                        double axis = b.Start.Z + d.Z * t, k = d.Length / hl, half = (arms[0].Box.Hi[2] - arms[0].Box.Lo[2]) / 2;
                        double c = b.DepthPosition == BeamDepth.Behind ? axis - sh / 2 * k : b.DepthPosition == BeamDepth.Front ? axis + sh / 2 * k : axis;
                        return Math.Abs(s.Z - c) + half <= sh / 2 * k + 1.0;
                    });
                    if (!ok) res.Add(post.PartTag + " arm misses the stringer web");
                }
                return res;
            });
        }

        [Fact]
        public void InsetStringer_BoltedAndBracketPlatesAreNotSlivers()
        {
            InsetSweep((p, r0) =>
            {
                var res = new List<string>();
                if (p.RailingTransitionMode != RailingTransitionMode.SlopeIntersection || p.RailingPostProfile == "P60*40*3") return res; // same feet
                foreach (RailingMountType m in new[] { RailingMountType.SideBoltedPlate, RailingMountType.SideBracketAngle, RailingMountType.SideStandoffBracket })
                {
                    p.RailingMountType = m;
                    StairGeometryResult r = StairGeometryEngine.Build(p);
                    foreach (Box b in r.Plates.Where(x => x.PartTag != null && x.PartTag.StartsWith("RL_MNT_")).Select(PlateBox))
                        if (b.Hi[2] - b.Lo[2] < 38) res.Add(m + " " + b.Name + " is only " + (b.Hi[2] - b.Lo[2]).ToString("0") + " high");
                }
                return res;
            });
        }

        [Fact]
        public void InsetStringer_PostsAreEvenlySpaced_AndRailsAreNotChopped()
        {
            InsetSweep((p, r) =>
            {
                var res = new List<string>();
                foreach (string side in new[] { "L", "R" })
                {
                    List<BeamSpec> posts = r.Beams.Where(b => b.Role == BeamRole.RailingPost && b.PartTag.StartsWith("RL_POST_" + side + "_")).ToList();
                    if (p.LayoutType == StairLayoutType.Straight)
                    {
                        var gaps = posts.Zip(posts.Skip(1), (a, b) => b.Start.X - a.Start.X).ToList();
                        if (gaps.Max() - gaps.Min() > 1 || gaps.Max() > 1101) res.Add(side + " bays " + string.Join(" ", gaps.Select(g => g.ToString("0"))));
                    }
                }
                if (p.LayoutType == StairLayoutType.StraightWithLanding && p.RailingTransitionMode != RailingTransitionMode.VerticalGooseneck)
                    foreach (BeamSpec b in r.Beams.Where(x => x.Role == BeamRole.RailingMidRail))
                        if (b.Start.DistanceTo(b.End) < 200) res.Add("mid rail piece of " + b.Start.DistanceTo(b.End).ToString("0"));
                return res;
            });
        }

        private static Point3 Mid(Point3 a, Point3 b) { return a + (b - a) * 0.5; }

        private static bool IsFrame(BeamSpec b) { return b.Role >= BeamRole.TreadFront && b.Role <= BeamRole.LandingStiffener || b.Role == BeamRole.Generic; }

        [Fact]
        public void EveryPost_FindsSomethingToStandOn()
        {
            Sweep((p, r) => r.Warnings.Where(w => w.Contains("bağlanacak parça")));
        }

        [Fact]
        public void EveryPost_TouchesItsFootOrHost()
        {
            Sweep((p, r) =>
            {
                List<Box> hosts = r.Plates.Where(x => x.Name != "TEKMELIK" && x.Name != "CAM_KLIPS" && x.Name != "PANEL_KULAK").Select(PlateBox)
                    .Concat(r.Beams.Where(IsFrame).Select(FrameBox).Where(x => x != null)).Concat(r.Beams.Where(b => b.Name == "KORK_KOL").Select(ArmBox)).ToList();
                var res = new List<string>();
                foreach (Box q in r.Beams.Where(b => b.Role == BeamRole.RailingPost).Select(PostBox))
                {
                    bool touch = hosts.Any(h => h.Vol(q, 0) > -2.5 && h.Vol(q, 1) > -2.5 && h.Vol(q, 2) > -2.5);
                    if (!touch)
                    {
                        // sloped box/channel stringer: distance from its axis line to the post face
                        touch = r.Beams.Where(b => b.Role == BeamRole.Stringer).Any(b => TouchesStringer(b, q));
                    }
                    if (!touch) res.Add("floating post " + q.Name + " at " + q.Lo[0].ToString("0") + "," + q.Lo[1].ToString("0") + "," + q.Lo[2].ToString("0"));
                }
                return res;
            });
        }

        private static bool TouchesStringer(BeamSpec b, Box q)
        {
            double h, w; ProfileDimensionParser.Parse(b.Profile, out h, out w);
            Vector3 d = (b.End - b.Start).Normalized();
            double cx = (q.Lo[0] + q.Hi[0]) / 2, cy = (q.Lo[1] + q.Hi[1]) / 2, hx = (q.Hi[0] - q.Lo[0]) / 2, hy = (q.Hi[1] - q.Lo[1]) / 2;
            double hl = Math.Sqrt(d.X * d.X + d.Y * d.Y); if (hl < 0.1) return false;
            double t = ((cx - b.Start.X) * d.X + (cy - b.Start.Y) * d.Y) / hl / hl;
            if (t < 0 || t > (b.End - b.Start).Length) return false;
            double side = Math.Abs((cx - b.Start.X) * d.Y - (cy - b.Start.Y) * d.X) / hl, post = Math.Abs(d.X) > Math.Abs(d.Y) ? hy : hx;
            double z = b.Start.Z + d.Z * t, dz = h / hl;
            return side - post - w / 2 < 2.5 && q.Lo[2] < z && q.Hi[2] > z - dz;
        }

        [Fact]
        public void PostsAndBars_StayOutOfStepsAndLandings()
        {
            Sweep((p, r) =>
            {
                List<Box> steps = r.Beams.Where(IsFrame).Select(FrameBox).Where(x => x != null).ToList();
                foreach (ContourPlateSpec c in r.Plates.Where(x => x.PartTag != null && (x.PartTag.StartsWith("STR_") && Math.Abs(x.Points[0].Z - x.Points[1].Z) < 0.1 && x.Points.Count == 4))) steps.Add(PlateBox(c));
                var res = new List<string>();
                foreach (Box q in r.Beams.Where(b => b.Role == BeamRole.RailingPost || b.Role == BeamRole.RailingBaluster).Select(PostBox))
                    foreach (Box s in steps)
                        if (s.Vol(q, 0) > 2 && s.Vol(q, 1) > 2 && s.Vol(q, 2) > 2) res.Add(q.Name + " runs into " + s.Name + " by " + Math.Min(s.Vol(q, 0), Math.Min(s.Vol(q, 1), s.Vol(q, 2))).ToString("0"));
                return res;
            });
        }

        [Fact]
        public void Posts_EndAtTheHandrail()
        {
            Sweep((p, r) =>
            {
                var rails = r.Beams.Where(b => b.Role == BeamRole.RailingHandrail).ToList();
                var res = new List<string>();
                foreach (BeamSpec post in r.Beams.Where(b => b.Role == BeamRole.RailingPost))
                {
                    double best = rails.Min(b => DistToLine(new Point3(post.Start.X, post.Start.Y, post.EndFitting.Origin.Z), b.Start, b.End));
                    if (best > 60) res.Add(post.PartTag + " top is " + best.ToString("0") + " mm from the handrail");
                }
                return res;
            });
        }

        [Fact]
        public void Bolts_KeepTheirEdgeDistanceInThePlate()
        {
            Sweep((p, r) =>
            {
                var res = new List<string>();
                foreach (BoltSpec b in r.Bolts.Where(x => x.PrimaryPartTag != null && x.PrimaryPartTag.StartsWith("RL_")))
                {
                    ContourPlateSpec pl = r.Plates.First(x => x.PartTag == b.PrimaryPartTag);
                    double halfX = (pl.Points[1] - pl.Points[0]).Length / 2, halfY = (pl.Points[2] - pl.Points[1]).Length / 2, e = 1.2 * (b.BoltSize + b.Tolerance);
                    if (b.DistX.Max(Math.Abs) > halfX - e + 0.1 || b.DistY.Max(Math.Abs) > halfY - e + 0.1) res.Add("bolt too close to the edge of " + pl.PartTag);
                    if (r.Beams.All(x => x.PartTag != b.SecondaryPartTag) && r.Plates.All(x => x.PartTag != b.SecondaryPartTag)) res.Add("bolt host missing " + b.SecondaryPartTag);
                }
                return res;
            });
        }

        [Fact]
        public void Balusters_KeepTheClearGap()
        {
            foreach (StairLayoutType layout in Enum.GetValues(typeof(StairLayoutType)))
            {
                var p = new StairParameters { LayoutType = layout, PickedVerticalRise = 3000, FirstFlightRisers = 8, LandingLength = 1200, FlightGap = 100, RailingLeftConfig = RailingSideConfig.FullGuardrail, RailingInfill = RailingInfillType.VerticalBalusters, RailingBalusterMaxGap = 110 };
                StairGeometryResult r = StairGeometryEngine.Build(p);
                var x = r.Beams.Where(b => b.Role == BeamRole.RailingBaluster || b.Role == BeamRole.RailingPost).Select(PostBox).ToList();
                foreach (Box a in x)
                {
                    // nearest neighbour ahead along the first flight
                    if (Math.Abs(a.Lo[1] - x[0].Lo[1]) > 25) continue;
                    var next = x.Where(b => b != a && Math.Abs(b.Lo[1] - x[0].Lo[1]) < 25 && b.Lo[0] > a.Lo[0]).Select(b => b.Lo[0] - a.Hi[0]).DefaultIfEmpty(0).Min();
                    if (a.Hi[0] < 1500) Assert.True(next <= 110.5, layout + " gap " + next.ToString("0"));
                }
            }
        }

        private static double DistToLine(Point3 q, Point3 a, Point3 b)
        {
            Vector3 d = b - a; double l = d.Length; if (l < 1e-6) return q.DistanceTo(a);
            double t = Math.Max(0, Math.Min(1, ((q.X - a.X) * d.X + (q.Y - a.Y) * d.Y + (q.Z - a.Z) * d.Z) / (l * l)));
            return q.DistanceTo(a + d * t);
        }
    }

    public class FirstRiserTests
    {
        [Fact]
        public void FirstStepIsHigher_OthersEqual_TopUnchanged()
        {
            foreach (StairLayoutType layout in Enum.GetValues(typeof(StairLayoutType)))
                foreach (double extra in new[] { -80.0, 0.0, 60.0, 100.0, 150.0 })
                {
                    var p = new StairParameters { LayoutType = layout, PickedVerticalRise = 3100, FirstRiserExtra = extra, FirstFlightRisers = 6, IncludeTopTread = true };
                    StairGeometryResult r = StairGeometryEngine.Build(p);
                    Assert.True(r.Success, string.Join(";", r.Errors));
                    Assert.Equal(3100.0, extra + r.RiserCount * r.RiserHeight, 6);
                    var z = r.Beams.Where(b => b.Role == BeamRole.TreadFront || b.Role == BeamRole.LandingFront || b.Role == BeamRole.Generic).Select(b => Math.Round(b.Start.Z, 2)).Distinct().OrderBy(q => q).ToList();
                    Assert.Equal(r.RiserHeight + extra, z[0], 1);
                    for (int i = 1; i < z.Count; i++) Assert.Equal(r.RiserHeight, z[i] - z[i - 1], 1);
                    Assert.Equal(3100.0, z[z.Count - 1], 1);
                }
        }

        [Fact]
        public void StairStillStandsOnTheSlab()
        {
            foreach (StairLayoutType layout in Enum.GetValues(typeof(StairLayoutType)))
                foreach (StringerType str in Enum.GetValues(typeof(StringerType)))
                    foreach (PlateStartEndStyle style in new[] { PlateStartEndStyle.FloorCutPlumb, PlateStartEndStyle.BevelToeCut, PlateStartEndStyle.HorizontalFoot })
                        foreach (double extra in new[] { -60.0, 50.0, 100.0, 200.0 })
                        {
                            var p = new StairParameters { LayoutType = layout, StringerType = str, PlateStartStyle = style, PickedVerticalRise = 3100, FirstRiserExtra = extra, FirstFlightRisers = 6, StringerBottomConn = StringerBottomConnType.None, BasePlateEnabled = false, ColumnMode = ColumnPlacementMode.None };
                            StairGeometryResult r = StairGeometryEngine.Build(p);
                            Assert.True(r.Success, string.Join(";", r.Errors));
                            string key = layout + "/" + str + "/" + style + "/" + extra;
                            double low = Math.Min(r.Plates.SelectMany(x => x.Points).Select(q => q.Z).DefaultIfEmpty(9999).Min(),
                                r.Beams.Where(b => b.Role == BeamRole.Stringer && b.StartFitting != null).Select(b => b.StartFitting.Origin.Z).DefaultIfEmpty(9999).Min());
                            Assert.True(Math.Abs(low) < 1.0, key + ": lowest point is at " + low.ToString("0.0"));
                        }
        }

        [Fact]
        public void TooLargeValue_IsRefused()
        {
            Assert.False(StairGeometryEngine.Build(new StairParameters { PickedVerticalRise = 1000, FirstRiserExtra = 950, RiserCount = 5 }).Success);
            Assert.False(StairGeometryEngine.Build(new StairParameters { PickedVerticalRise = 3000, FirstRiserExtra = -300 }).Success);
        }
    }
}
