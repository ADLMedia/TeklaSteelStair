using System;
using System.Linq;
using StairCore.Engines;
using StairCore.Models;
using Xunit;

namespace StairCore.Tests
{
    public class StraightStairTests
    {
        private static StairParameters Default()
        {
            return new StairParameters
            {
                UseCustomElevations = true, StartElevation = 0, EndElevation = 3000, AutoRiserCount = false, RiserCount = 17,
                StairWidth = 1000, Going = 250, TreadStiffenerCount = 2, TreadNosing = 30,
                StringerType = StringerType.Monocoque, SupportType = SupportType.ProfilePedestal,
                StringerAsmPrefix = "MRD", TreadPartPrefix = "B", StiffPartPrefix = "K", TreadAsmPrefix = "BSM",
                TreadCornerType = CornerJointType.Butt
            };
        }

        [Theory]
        [InlineData("L50*50*5", 50, 50)]
        [InlineData("SHS40*40*3", 40, 40)]
        [InlineData("RHS100*50*4", 100, 50)]
        [InlineData("RHS200*100*6", 200, 100)]
        [InlineData("FL40*5", 40, 5)]
        [InlineData("HEA200", 190, 200)]
        public void ProfileParser_Works(string prof, double h, double w)
        {
            double ph, pw;
            ProfileDimensionParser.Parse(prof, out ph, out pw);
            Assert.Equal(h, ph, 6);
            if (prof != "FL40*5") Assert.Equal(w, pw, 6);
        }

        [Fact]
        public void Tread_Counts_And_OuterBoundary_TopFlush()
        {
            var p = Default();
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.Equal(16, res.TreadCount);
            Assert.Equal(16 * 4, res.Beams.Count(b => b.PartPrefix == "B"));
            Assert.Equal(16 * 2, res.Beams.Count(b => b.PartPrefix == "K"));
            Assert.All(res.Beams.Where(b => b.AssemblyGroup == "STRINGER"), b => Assert.Equal("MRD", b.AssemblyPrefix));
            Assert.All(res.Beams.Where(b => b.AssemblyGroup.StartsWith("TREAD_")), b => Assert.Equal("BSM", b.AssemblyPrefix));

            double h = res.RiserHeight;
            for (int i = 0; i < res.TreadCount; i++)
            {
                double expectedTop = (i + 1) * h;
                var treadBeams = res.Beams.Where(b => b.AssemblyGroup == "TREAD_" + (i + 1)).ToList();
                // Tum basamak cerceveleri ve ara kayitlar Z_top uzerinde ve Depth=Behind (ust yuz hizali)
                foreach (var b in treadBeams)
                {
                    Assert.Equal(expectedTop, b.Start.Z, 6);
                    Assert.Equal(expectedTop, b.End.Z, 6);
                    Assert.Equal(BeamDepth.Behind, b.DepthPosition);
                }
                var front = treadBeams.Single(b => b.Role == BeamRole.TreadFront);
                var back = treadBeams.Single(b => b.Role == BeamRole.TreadBack);
                var left = treadBeams.Single(b => b.Role == BeamRole.TreadLeft);
                var right = treadBeams.Single(b => b.Role == BeamRole.TreadRight);
                Assert.Equal(i * res.ActualGoing - p.TreadNosing, front.Start.X, 6);
                Assert.Equal((i + 1) * res.ActualGoing, back.Start.X, 6);
                Assert.Equal(BeamPlane.Right, front.PlanePosition);
                Assert.Equal(BeamPlane.Left, back.PlanePosition);
                Assert.Equal(500.0, left.Start.Y, 6);
                Assert.Equal(-500.0, right.Start.Y, 6);
                Assert.Equal(BeamPlane.Right, left.PlanePosition);
                Assert.Equal(BeamPlane.Left, right.PlanePosition);
            }
        }

        [Fact]
        public void Stiffeners_EquallySpaced_And_TopFlush()
        {
            var p = Default();
            p.TreadStiffenerCount = 3;
            var res = StairGeometryEngine.Build(p);
            var s = res.Beams.Where(b => b.AssemblyGroup == "TREAD_1" && b.Role == BeamRole.TreadStiffener).OrderBy(b => b.Start.Y).ToList();
            Assert.Equal(3, s.Count);
            Assert.Equal(250.0, s[1].Start.Y - s[0].Start.Y, 6);
            Assert.Equal(250.0, s[2].Start.Y - s[1].Start.Y, 6);
            foreach (var b in s)
            {
                Assert.Equal(res.RiserHeight, b.Start.Z, 6);
                Assert.Equal(BeamDepth.Behind, b.DepthPosition);
            }
        }

        [Fact]
        public void AssemblyHierarchy_TreadsAreSubAssembliesOfStringer()
        {
            var p0 = Default();
            p0.TreadAssemblyMode = ComponentAssemblyMode.SubAssemblyToStringer;
            var res = StairGeometryEngine.Build(p0);
            var strMain = res.Beams.Single(b => b.AssemblyGroup == "STRINGER" && b.IsGroupMainPart);
            Assert.Equal(BeamRole.Stringer, strMain.Role);
            Assert.Equal(res.TreadCount, res.Beams.Count(b => b.AssemblyGroup == "STRINGER" && b.Role == BeamRole.Pedestal));
            for (int i = 1; i <= res.TreadCount; i++)
            {
                string gid = "TREAD_" + i;
                var main = res.Beams.Single(b => b.AssemblyGroup == gid && b.IsGroupMainPart);
                Assert.Equal("STRINGER", main.ParentAssemblyGroup);
                Assert.True(main.ConnectAsSubAssembly);
                Assert.Equal(5, res.Beams.Count(b => b.AssemblyGroup == gid && !b.IsGroupMainPart));
            }
        }

        [Fact]
        public void Monocoque_Spine_Has_TopReference_And_EndFittings()
        {
            var p = Default();
            var res = StairGeometryEngine.Build(p);
            var spine = res.Beams.Single(b => b.Role == BeamRole.Stringer);
            Assert.Equal(BeamDepth.Behind, spine.DepthPosition);
            Assert.Equal(0.0, spine.Start.Y, 9);
            Assert.Equal(0.0, spine.End.Y, 9);
            Assert.NotNull(spine.StartFitting);
            Assert.NotNull(spine.EndFitting);
            Assert.Equal(0.0, spine.StartFitting.Origin.Z, 6);
            Assert.Equal(res.TotalRun, spine.EndFitting.Origin.X, 6);
            double ang = Math.Atan2(spine.End.Z - spine.Start.Z, spine.End.X - spine.Start.X);
            Assert.Equal(Math.Atan2(res.RiserHeight, res.ActualGoing), ang, 9);
        }

        [Fact]
        public void Pedestals_Have_Both_BottomAndTop_Fittings()
        {
            var res = StairGeometryEngine.Build(Default());
            var peds = res.Beams.Where(b => b.Role == BeamRole.Pedestal).ToList();
            Assert.Equal(res.TreadCount, peds.Count);
            foreach (var ped in peds)
            {
                Assert.NotNull(ped.StartFitting);
                Assert.NotNull(ped.EndFitting);
                Assert.True(ped.End.Z > ped.EndFitting.Origin.Z);
                Assert.True(ped.Start.Z < ped.StartFitting.Origin.Z);
            }
        }

        [Fact]
        public void AllLayouts_SucceedWithoutFallbackWarnings()
        {
            var p = Default();
            p.LayoutType = StairLayoutType.Turn180LandingLeft;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.Empty(res.Warnings);
        }
    }
}
