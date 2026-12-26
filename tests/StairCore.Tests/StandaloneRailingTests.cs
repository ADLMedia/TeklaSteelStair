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
    /// <summary>Railing without a stair: measured on the finished parts, for level, sloped, angled and closed edges.</summary>
    public class StandaloneRailingTests
    {
        private static readonly Dictionary<string, Point3[]> Shapes = new Dictionary<string, Point3[]>
        {
            { "straight", new[] { P(0, 0, 0), P(6000, 0, 0) } },
            { "short", new[] { P(0, 0, 0), P(900, 0, 0) } },
            { "L", new[] { P(0, 0, 500), P(4000, 0, 500), P(4000, 3000, 500) } },
            { "Lright", new[] { P(0, 0, 0), P(4000, 0, 0), P(4000, -3000, 0) } },
            { "Z", new[] { P(0, 0, 0), P(2000, 0, 0), P(2000, 1500, 0), P(5000, 1500, 0) } },
            { "bay", new[] { P(0, 0, 0), P(2000, 0, 0), P(3000, 1000, 0), P(3000, 3000, 0) } },
            { "sharp", new[] { P(0, 0, 0), P(4000, 0, 0), P(1500, 2500, 0) } },
            { "ramp", new[] { P(0, 0, 0), P(6000, 0, 480) } },
            { "rampAndLanding", new[] { P(0, 0, 0), P(3000, 0, 0), P(8000, 0, 500), P(10000, 0, 500), P(10000, 3000, 500) } },
            { "stairPitch", new[] { P(0, 0, 0), P(2000, 0, 0), P(5000, 0, 1900), P(7000, 0, 1900) } },
            { "stairPitchDown", new[] { P(0, 0, 1900), P(2000, 0, 1900), P(5000, 0, 0), P(7000, 0, 0) } }
        };
        private static readonly Dictionary<string, Point3[]> Loops = new Dictionary<string, Point3[]>
        {
            { "opening", new[] { P(0, 0, 0), P(4000, 0, 0), P(4000, 2500, 0), P(0, 2500, 0) } },
            { "hexagon", new[] { P(2000, 0, 0), P(4000, 0, 0), P(5000, 1732, 0), P(4000, 3464, 0), P(2000, 3464, 0), P(1000, 1732, 0) } }
        };

        private static Point3 P(double x, double y, double z) { return new Point3(x, y, z); }

        private class Case { public string Key; public StairParameters P; public RailingRunInput In; }

        private static IEnumerable<Case> Cases()
        {
            foreach (var s in Shapes.Select(x => new { x.Key, x.Value, Closed = false }).Concat(Loops.Select(x => new { x.Key, x.Value, Closed = true })))
                foreach (double turn in new[] { 0.0, 90.0, 33.0 })
                    foreach (bool left in new[] { true, false })
                        foreach (RailingMountType mount in Enum.GetValues(typeof(RailingMountType)))
                            for (int v = 0; v < 6; v++)
                                yield return new Case
                                {
                                    Key = s.Key + "/" + turn + "/" + (left ? "left" : "right") + "/" + mount + "/" + v,
                                    In = new RailingRunInput { Points = s.Value.Select(q => Turn(q, turn)).ToList(), FloorOnLeft = left, Closed = s.Closed, FloorFinish = v == 2 ? 80 : 0 },
                                    P = new StairParameters
                                    {
                                        RailingMountType = mount, RailingInfill = (RailingInfillType)v, RailingRailMountStyle = (RailingRailMountStyle)(v % 4), RailingTransitionMode = (RailingTransitionMode)(v % 3),
                                        RailingPostSpacingMode = (RailingPostSpacingMode)(v % 4), RailingPostSpacingList = "1000 1000", RailingPostProfile = v == 4 ? "PL12*50" : v == 1 ? "P40*40*3" : "D42.4*3.2",
                                        RailingKickplateMode = (RailingKickplateMode)(v % 3), RailingGrabRailEnabled = v == 3, RailingStartEndStyle = (RailingEndStyle)(v % 5), RailingTopEndStyle = (RailingEndStyle)((v + 1) % 5)
                                    }
                                };
        }

        private static Point3 Turn(Point3 q, double deg)
        {
            double a = deg * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
            return new Point3(q.X * c - q.Y * s, q.X * s + q.Y * c, q.Z);
        }

        private static void Sweep(Func<Case, StairGeometryResult, IEnumerable<string>> check)
        {
            var bad = new List<string>(); int n = 0;
            System.Threading.Tasks.Parallel.ForEach(Cases(), c =>
            {
                StairGeometryResult r = StandaloneRailing.Build(c.P, c.In);
                string s = !r.Success ? string.Join(";", r.Errors) : r.Warnings.Count > 0 ? string.Join(";", r.Warnings) : check(c, r).FirstOrDefault();
                lock (bad) { n++; if (s != null) bad.Add(c.Key + ": " + s); }
            });
            bad.Sort(StringComparer.Ordinal);
            Assert.True(bad.Count == 0, bad.Count + " of " + n + " railings\n" + string.Join("\n", bad.Take(30)));
        }

        private static List<BeamSpec> Posts(StairGeometryResult r) { return r.Beams.Where(b => b.Role == BeamRole.RailingPost).ToList(); }

        private static double Lat(BeamSpec b)
        {
            double h, w; ProfileDimensionParser.Parse(b.Profile, out h, out w);
            return Math.Abs(b.CheckExtent - h) < 0.1 ? w : h;
        }

        /// <summary>Signed distance to the nearest picked edge, outside positive, and the floor level there.</summary>
        private static double FromEdge(Case c, Point3 q, out double z)
        {
            List<Point3> e = c.In.Points.ToList(); if (c.In.Closed) e.Add(e[0]);
            double best = double.MaxValue, sign = 1; z = 0;
            for (int i = 0; i < e.Count - 1; i++)
            {
                double dx = e[i + 1].X - e[i].X, dy = e[i + 1].Y - e[i].Y, l = Math.Sqrt(dx * dx + dy * dy);
                double t = ((q.X - e[i].X) * dx + (q.Y - e[i].Y) * dy) / l / l;
                if (t < -1e-6 || t > 1 + 1e-6) continue;
                double d = ((q.X - e[i].X) * dy - (q.Y - e[i].Y) * dx) / l; // right of the edge is positive
                if (Math.Abs(d) >= best) continue;
                best = Math.Abs(d); sign = Math.Sign(d); z = e[i].Z + (e[i + 1].Z - e[i].Z) * t;
            }
            return best * sign * (c.In.FloorOnLeft ? 1 : -1);
        }

        [Fact]
        public void Posts_StandWhereTheMountNeedsThem()
        {
            Sweep((c, r) =>
            {
                var res = new List<string>();
                RailingMountType m = c.P.RailingMountType;
                bool top = m == RailingMountType.AutoByStringer || m == RailingMountType.TopWelded || m == RailingMountType.TopBasePlate;
                foreach (BeamSpec b in Posts(r))
                {
                    double z, d = FromEdge(c, b.Start, out z), half = Lat(b) / 2, foot = b.StartFitting.Origin.Z;
                    if (top && d > -half + 0.5) res.Add(b.PartTag + " top mounted post is not on the floor: " + d.ToString("0"));
                    if (top && (foot < z - 1.0 || foot > z + 16.0)) res.Add(b.PartTag + " foot is " + (foot - z).ToString("0") + " from the floor");
                    if (!top && d < half - 0.5) res.Add(b.PartTag + " side mounted post is inside the edge: " + d.ToString("0"));
                    if (!top && (foot > z || foot < z - 201.0)) res.Add(b.PartTag + " side foot is " + (foot - z).ToString("0") + " from the floor");
                }
                return res;
            });
        }

        [Fact]
        public void HandrailRunsAtTheAskedHeight_AndPostsReachIt()
        {
            Sweep((c, r) =>
            {
                var res = new List<string>();
                bool level = c.In.Points.All(q => Math.Abs(q.Z - c.In.Points[0].Z) < 1);
                var rails = r.Beams.Where(b => b.Role == BeamRole.RailingHandrail).ToList();
                if (rails.Count == 0) res.Add("no handrail");
                if (level)
                    foreach (BeamSpec b in Posts(r))
                    {
                        double z, d = FromEdge(c, b.Start, out z), want = z + c.In.FloorFinish + 1100;
                        double axis = rails.Where(x => Math.Abs(x.Start.Z - x.End.Z) < 1).Max(x => x.Start.Z) + 21.2;
                        if (Math.Abs(axis - want) > 0.5) res.Add("handrail top is at " + axis + ", wanted " + want);
                    }
                foreach (BeamSpec b in Posts(r))
                {
                    var tip = new Point3(b.Start.X, b.Start.Y, b.EndFitting.Origin.Z);
                    double gap = rails.Min(x => ToLine(tip, x.Start, x.End));
                    if (gap > 60) res.Add(b.PartTag + " ends " + gap.ToString("0") + " mm from the handrail");
                }
                return res;
            });
        }

        [Fact]
        public void PostSpacing_StaysWithinTheLimit()
        {
            Sweep((c, r) =>
            {
                var res = new List<string>();
                List<BeamSpec> posts = Posts(r);
                for (int i = 0; i < posts.Count; i++)
                    for (int j = i + 1; j < posts.Count; j++)
                        if (Flat(posts[i].Start, posts[j].Start) < 60) res.Add("two posts at one place: " + posts[i].PartTag + " " + posts[j].PartTag);
                if (c.P.RailingPostSpacingMode == RailingPostSpacingMode.MaxSpacingEqual)
                    for (int i = 1; i < posts.Count; i++)
                        if (Flat(posts[i - 1].Start, posts[i].Start) > 1200 + 210) res.Add("bay of " + Flat(posts[i - 1].Start, posts[i].Start).ToString("0"));
                if (c.In.Closed && Flat(posts[0].Start, posts[posts.Count - 1].Start) > 1410 && c.P.RailingPostSpacingMode == RailingPostSpacingMode.MaxSpacingEqual) res.Add("loop is not closed");
                return res;
            });
        }

        [Fact]
        public void FootPlates_DoNotRunIntoEachOther()
        {
            Sweep((c, r) =>
            {
                var res = new List<string>();
                List<ContourPlateSpec> foot = r.Plates.Where(x => x.PartTag != null && x.PartTag.StartsWith("RL_MNT_")).ToList();
                for (int i = 0; i < foot.Count; i++)
                    for (int j = i + 1; j < foot.Count; j++)
                        if (Overlap(foot[i], foot[j])) res.Add(foot[i].PartTag + " runs into " + foot[j].PartTag);
                return res;
            });
        }

        [Fact]
        public void Bolts_StayInTheirOwnPlate()
        {
            Sweep((c, r) =>
            {
                var res = new List<string>();
                foreach (BoltSpec b in r.Bolts)
                    if (r.Plates.All(x => x.PartTag != b.PrimaryPartTag)) res.Add("bolts without a plate " + b.PrimaryPartTag);
                    else
                    {
                        ContourPlateSpec pl = r.Plates.First(x => x.PartTag == b.PrimaryPartTag);
                        Vector3 along = (pl.Points[1] - pl.Points[0]).Normalized(), x = (b.SecondPosition - b.FirstPosition).Normalized();
                        if (Math.Abs(Vector3.Dot(along, x)) < 0.999) res.Add("bolt group is turned against " + pl.PartTag);
                    }
                RailingMountType m = c.P.RailingMountType;
                if ((m == RailingMountType.TopBasePlate || m == RailingMountType.SideBoltedPlate) && r.Bolts.Count != Posts(r).Count) res.Add(r.Bolts.Count + " hole groups for " + Posts(r).Count + " posts");
                return res;
            });
        }

        [Fact]
        public void TurnedPlan_GivesTheSameParts()
        {
            foreach (var s in Shapes)
            {
                StairGeometryResult a = Make(s.Value, 0), b = Make(s.Value, 33);
                Assert.Equal(a.Beams.Count, b.Beams.Count);
                Assert.Equal(a.Plates.Count, b.Plates.Count);
                for (int i = 0; i < a.Beams.Count; i++) Assert.Equal(a.Beams[i].Start.DistanceTo(a.Beams[i].End), b.Beams[i].Start.DistanceTo(b.Beams[i].End), 3);
            }
        }

        private static StairGeometryResult Make(Point3[] pts, double turn)
        {
            return StandaloneRailing.Build(new StairParameters { RailingInfill = RailingInfillType.VerticalBalusters }, new RailingRunInput { Points = pts.Select(q => Turn(q, turn)).ToList() });
        }

        [Fact]
        public void UsingItLeavesTheStairSettingsAlone()
        {
            var p = new StairParameters { RailingMountType = RailingMountType.AutoByStringer, StairWidth = 1200 };
            StandaloneRailing.Build(p, new RailingRunInput { Points = Loops["opening"].ToList(), Closed = true });
            Assert.Equal(1200, p.StairWidth);
            Assert.Equal(RailingMountType.AutoByStringer, p.RailingMountType);
        }

        [Fact]
        public void PickingTheFirstPointAgain_ClosesTheLoop()
        {
            List<Point3> pts = Loops["opening"].ToList();
            var open = new RailingRunInput { Points = pts.Concat(new[] { pts[0] }).ToList() };
            var flag = new RailingRunInput { Points = pts, Closed = true };
            Assert.Equal(StandaloneRailing.Build(new StairParameters(), flag).Beams.Count, StandaloneRailing.Build(new StairParameters(), open).Beams.Count);
        }

        [Fact]
        public void BadPicks_AreExplained()
        {
            foreach (Point3[] pts in new[] { new Point3[0], new[] { P(0, 0, 0) }, new[] { P(0, 0, 0), P(0, 0, 3000) }, new[] { P(0, 0, 0), P(1000, 0, 3000) }, new[] { P(0, 0, 0), P(3000, 0, 0), P(0, 200, 0) } })
            {
                StairGeometryResult r = StandaloneRailing.Build(new StairParameters(), new RailingRunInput { Points = pts.ToList() });
                Assert.False(r.Success);
                Assert.NotEqual(r.Errors[0], NoticeText.Localize(r.Errors[0], false)); // has an English version
            }
        }

        [Fact]
        public void WallHandrail_HasNoPosts()
        {
            StairGeometryResult r = StandaloneRailing.Build(new StairParameters(), new RailingRunInput { Points = Shapes["L"].ToList(), WallHandrailOnly = true });
            Assert.True(r.Success);
            Assert.Empty(Posts(r));
            Assert.Contains(r.Beams, b => b.Role == BeamRole.RailingBracket);
            // The picked line is the wall face: the rail is on the floor side and the bracket reaches the wall
            foreach (bool left in new[] { true, false })
            {
                var c = new Case { In = new RailingRunInput { Points = Shapes["straight"].ToList(), WallHandrailOnly = true, FloorOnLeft = left } };
                r = StandaloneRailing.Build(new StairParameters(), c.In);
                double z;
                Assert.All(r.Beams.Where(b => b.Role == BeamRole.RailingHandrail), b => Assert.InRange(FromEdge(c, b.Start, out z), -120, -40));
                Assert.All(r.Plates, x => Assert.All(x.Points, q => Assert.InRange(FromEdge(c, q, out z), -20, 1)));
            }
        }

        private static double Flat(Point3 a, Point3 b) { return Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)); }

        private static double ToLine(Point3 q, Point3 a, Point3 b)
        {
            Vector3 d = b - a; double t = Math.Max(0, Math.Min(1, Vector3.Dot(q - a, d) / Math.Max(1e-9, Vector3.Dot(d, d))));
            return q.DistanceTo(a + d * t);
        }

        /// <summary>Separating axis test between two plates taken as boxes.</summary>
        private static bool Overlap(ContourPlateSpec a, ContourPlateSpec b)
        {
            Vector3[] u = Axes(a), v = Axes(b);
            foreach (Vector3 x in u.Concat(v).Concat(u.SelectMany(i => v.Select(j => Vector3.Cross(i, j)))))
            {
                if (x.Length < 1e-3) continue;
                Vector3 n = x.Normalized();
                double[] p = Corners(a, u[2]).Select(q => q.X * n.X + q.Y * n.Y + q.Z * n.Z).ToArray(), o = Corners(b, v[2]).Select(q => q.X * n.X + q.Y * n.Y + q.Z * n.Z).ToArray();
                if (Math.Min(p.Max(), o.Max()) - Math.Max(p.Min(), o.Min()) < 1.0) return false;
            }
            return true;
        }

        private static Vector3[] Axes(ContourPlateSpec p)
        {
            Vector3 a = (p.Points[1] - p.Points[0]).Normalized(), b = (p.Points[2] - p.Points[1]).Normalized();
            return new[] { a, b, Vector3.Cross(a, b).Normalized() };
        }

        private static IEnumerable<Point3> Corners(ContourPlateSpec p, Vector3 n) { return p.Points.SelectMany(q => new[] { q + n * (p.Thickness / 2), q + n * (-p.Thickness / 2) }); }
    }
}
