using System;
using System.Collections.Generic;
using System.Linq;
using StairCore.Engines;
using StairCore.Models;
using Xunit;

namespace StairCore.Tests
{
    public class RailingTests
    {
        private static StairParameters MakeBase(StairLayoutType layout = StairLayoutType.Straight)
        {
            return new StairParameters
            {
                LayoutType = layout,
                StringerType = StringerType.Dualcoque,
                TreadType = TreadType.FramedWithStiffeners,
                StartElevation = 0,
                EndElevation = 3000,
                RiserCount = 16,
                StairWidth = 1100,
                Going = 280,
                FirstFlightRisers = 8,
                LandingLength = 1100,
                FlightGap = 200,
                TopLandingEnabled = false,
                RailingSide = RailingSideMode.BothSides
            };
        }

        private static bool IsRailingRole(BeamRole r)
        {
            return r == BeamRole.RailingPost
                || r == BeamRole.RailingHandrail
                || r == BeamRole.RailingMidRail
                || r == BeamRole.RailingBaluster
                || r == BeamRole.RailingKickplate;
        }

        [Fact]
        public void DefaultV1_RailingSideNone_ProducesZeroRailingParts()
        {
            var p = new StairParameters
            {
                LayoutType = StairLayoutType.Turn90LandingRight,
                StartElevation = 0,
                EndElevation = 3000,
                RiserCount = 16
            };
            Assert.Equal(RailingSideMode.None, p.RailingSide);

            var res = StairGeometryEngine.Build(p);
            Assert.DoesNotContain(res.Beams, b => IsRailingRole(b.Role));
            Assert.DoesNotContain(res.PolyBeams, pb => pb.Name == p.RailingTopName);
            Assert.DoesNotContain(res.Plates, pl => pl.Name == p.RailingMountPlateName || pl.Name == "DUVAR_FLANS");
        }

        [Theory]
        [InlineData(RailingSideMode.LeftOnly)]
        [InlineData(RailingSideMode.RightOnly)]
        [InlineData(RailingSideMode.BothSides)]
        public void RailingSideModes_GenerateExpectedPostCounts(RailingSideMode side)
        {
            var p = MakeBase(StairLayoutType.Straight);
            p.RailingSide = side;
            var res = StairGeometryEngine.Build(p);

            int posts = res.Beams.Count(b => b.Role == BeamRole.RailingPost);
            int topRails = res.Beams.Count(b => b.Role == BeamRole.RailingHandrail);
            Assert.True(posts >= 3);
            Assert.True(topRails >= 1);

            if (side == RailingSideMode.BothSides)
            {
                var pLeft = MakeBase(StairLayoutType.Straight);
                pLeft.RailingSide = RailingSideMode.LeftOnly;
                int leftPosts = StairGeometryEngine.Build(pLeft).Beams.Count(b => b.Role == BeamRole.RailingPost);
                Assert.Equal(leftPosts * 2, posts);
            }
        }

        public static IEnumerable<object[]> AllLayoutsAndStringers()
        {
            foreach (StairLayoutType layout in Enum.GetValues(typeof(StairLayoutType)))
            {
                foreach (StringerType str in Enum.GetValues(typeof(StringerType)))
                    yield return new object[] { layout, str };
            }
        }

        [Theory]
        [MemberData(nameof(AllLayoutsAndStringers))]
        public void AllTenLayouts_AndAllFourStringers_GenerateValidRailingGeometry(StairLayoutType layout, StringerType str)
        {
            var p = MakeBase(layout);
            p.StringerType = str;
            p.TopLandingEnabled = (layout == StairLayoutType.Straight || layout == StairLayoutType.Turn90LandingRight);
            p.RailingSide = RailingSideMode.BothSides;

            var res = StairGeometryEngine.Build(p);

            var railBeams = res.Beams.Where(b => IsRailingRole(b.Role)).ToList();
            Assert.True(railBeams.Count > 0, $"No railing beams for {layout} / {str}");
            Assert.Contains(railBeams, b => b.Role == BeamRole.RailingPost);
            Assert.Contains(railBeams, b => b.Role == BeamRole.RailingHandrail);

            foreach (var b in railBeams)
            {
                Assert.False(double.IsNaN(b.Start.X) || double.IsNaN(b.Start.Y) || double.IsNaN(b.Start.Z));
                Assert.False(double.IsNaN(b.End.X) || double.IsNaN(b.End.Y) || double.IsNaN(b.End.Z));
                Assert.True((b.End - b.Start).Length > 5.0, $"Degenerate railing beam {b.Role} in {layout}/{str}");
            }
        }

        [Fact]
        public void FlightHeight_And_LandingHeight_Respected()
        {
            var p = MakeBase(StairLayoutType.StraightWithLanding);
            p.RailingFlightHeight = 980;
            p.RailingLandingHeight = 1120;
            p.RailingMountType = RailingMountType.TopWelded;
            p.RailingStartEndStyle = RailingEndStyle.StraightCut;
            p.RailingTopEndStyle = RailingEndStyle.StraightCut;

            var res = StairGeometryEngine.Build(p);
            var posts = res.Beams.Where(b => b.Role == BeamRole.RailingPost).ToList();
            Assert.True(posts.Count >= 6);
            double maxPostZ = posts.Max(b => Math.Max(b.Start.Z, b.End.Z));
            double minPostTopZ = posts.Min(b => Math.Max(b.Start.Z, b.End.Z));
            Assert.True(maxPostZ > p.EndElevation + 900.0);
            Assert.True(minPostTopZ >= p.StartElevation + 900.0);
        }

        [Fact]
        public void ShorterMaxPostSpacing_GeneratesMoreStanchions()
        {
            var pWide = MakeBase(StairLayoutType.Straight);
            pWide.RailingMaxPostSpacing = 2000;
            int widePosts = StairGeometryEngine.Build(pWide).Beams.Count(b => b.Role == BeamRole.RailingPost);

            var pTight = MakeBase(StairLayoutType.Straight);
            pTight.RailingMaxPostSpacing = 700;
            int tightPosts = StairGeometryEngine.Build(pTight).Beams.Count(b => b.Role == BeamRole.RailingPost);

            Assert.True(tightPosts > widePosts, $"Expected tight ({tightPosts}) > wide ({widePosts})");
        }

        [Fact]
        public void InfillModes_Horizontal_Vertical_And_Both()
        {
            var pHoriz = MakeBase(StairLayoutType.Straight);
            pHoriz.RailingInfill = RailingInfillType.HorizontalRails;
            pHoriz.RailingMidRailCount = 3;
            var rHoriz = StairGeometryEngine.Build(pHoriz);
            Assert.True(rHoriz.Beams.Count(b => b.Role == BeamRole.RailingMidRail) >= 6);
            Assert.Equal(0, rHoriz.Beams.Count(b => b.Role == BeamRole.RailingBaluster));

            var pVert = MakeBase(StairLayoutType.Straight);
            pVert.RailingInfill = RailingInfillType.VerticalBalusters;
            pVert.RailingBalusterMaxGap = 115;
            var rVert = StairGeometryEngine.Build(pVert);
            Assert.True(rVert.Beams.Count(b => b.Role == BeamRole.RailingBaluster) >= 20);
            Assert.True(rVert.Beams.Count(b => b.Role == BeamRole.RailingBottomRail) >= 2);

            var pBoth = MakeBase(StairLayoutType.Straight);
            pBoth.RailingInfill = RailingInfillType.RailsAndBalusters;
            pBoth.RailingMidRailCount = 2;
            var rBoth = StairGeometryEngine.Build(pBoth);
            Assert.True(rBoth.Beams.Count(b => b.Role == BeamRole.RailingMidRail) >= 4);
            Assert.True(rBoth.Beams.Count(b => b.Role == BeamRole.RailingBaluster) >= 20);
        }

        [Fact]
        public void KickplateModes_None_LandingsOnly_AllFlightsAndLandings()
        {
            var pNone = MakeBase(StairLayoutType.Turn90LandingRight);
            pNone.RailingKickplateMode = RailingKickplateMode.None;
            Assert.Equal(0, StairGeometryEngine.Build(pNone).Plates.Count(pl => pl.Name == pNone.RailingKickplateName));

            var pLand = MakeBase(StairLayoutType.Turn90LandingRight);
            pLand.RailingKickplateMode = RailingKickplateMode.LandingsOnly;
            int landCount = StairGeometryEngine.Build(pLand).Plates.Count(pl => pl.Name == pLand.RailingKickplateName);
            Assert.True(landCount > 0);

            var pAll = MakeBase(StairLayoutType.Turn90LandingRight);
            pAll.RailingKickplateMode = RailingKickplateMode.AllFlightsAndLandings;
            int allCount = StairGeometryEngine.Build(pAll).Plates.Count(pl => pl.Name == pAll.RailingKickplateName);
            Assert.True(allCount > landCount);
        }

        [Fact]
        public void CornerTypes_Miter3D_And_BentPolyBeam()
        {
            var pMiter = MakeBase(StairLayoutType.Turn90LandingRight);
            pMiter.RailingCornerType = RailingCornerType.Miter3D;
            var rMiter = StairGeometryEngine.Build(pMiter);
            Assert.Contains(rMiter.Beams, b => b.Role == BeamRole.RailingHandrail && (b.StartFitting != null || b.EndFitting != null));

            var pBent = MakeBase(StairLayoutType.Turn90LandingRight);
            pBent.RailingCornerType = RailingCornerType.BentPolyBeam;
            pBent.RailingBendRadius = 110;
            var rBent = StairGeometryEngine.Build(pBent);
            Assert.Contains(rBent.PolyBeams, pb => pb.Name == pBent.RailingTopName && pb.Points.Any(pt => pt.RoundingRadius > 0));
        }

        [Theory]
        [InlineData(RailingEndStyle.StraightCut)]
        [InlineData(RailingEndStyle.HorizontalExtension)]
        [InlineData(RailingEndStyle.ReturnToPost)]
        [InlineData(RailingEndStyle.WallReturn)]
        public void AllEndReturnStyles_GenerateValidParts(RailingEndStyle style)
        {
            var p = MakeBase(StairLayoutType.Straight);
            p.RailingStartEndStyle = style;
            p.RailingTopEndStyle = style;
            p.RailingEndExtension = 180;
            var res = StairGeometryEngine.Build(p);

            int topBeams = res.Beams.Count(b => b.Role == BeamRole.RailingHandrail);
            if (style == RailingEndStyle.StraightCut)
                Assert.Equal(2, topBeams);
            else if (style == RailingEndStyle.HorizontalExtension)
                Assert.True(topBeams >= 6);
            else if (style == RailingEndStyle.ReturnToPost)
                Assert.True(topBeams >= 10);
            else if (style == RailingEndStyle.WallReturn)
            {
                Assert.True(topBeams >= 6);
                Assert.Contains(res.Plates, pl => pl.Name == "DUVAR_FLANS");
            }
        }

        [Theory]
        [InlineData(RailingMountType.AutoByStringer, true)] // channel stringer: bolted side plate
        [InlineData(RailingMountType.TopWelded, false)]
        [InlineData(RailingMountType.TopBasePlate, true)]
        [InlineData(RailingMountType.SideBoltedPlate, true)]
        [InlineData(RailingMountType.SideStandoffBracket, true)]
        [InlineData(RailingMountType.TreadSideMounted, false)]
        [InlineData(RailingMountType.SideWelded, false)]
        public void AllMountTypes_And_BoltHoleDeletion(RailingMountType mount, bool expectsPlates)
        {
            var p = MakeBase(StairLayoutType.Straight);
            p.RailingMountType = mount;
            p.StringerProfile = "UPN200"; // open section: a side plate can be bolted
            p.TreadCoverEnabled = true;
            p.TreadCoverThickness = 5;
            p.RailingBoltMode = BoltCreationMode.BoltsAndHoles;
            p.RailingBoltDistX = "80";
            p.RailingBoltDistY = "60";
            p.RailingBoltDeleteList = "2";
            p.StringerBottomConn = StringerBottomConnType.None;
            p.StringerTopConn = StringerTopConnType.None;

            var res = StairGeometryEngine.Build(p);
            var mntPlates = res.Plates.Where(pl => pl.Name == p.RailingMountPlateName).ToList();
            if (expectsPlates)
            {
                Assert.True(mntPlates.Count > 0, $"Expected mount plates for {mount}");
                Assert.True(res.Bolts.Count > 0, $"Expected bolts for {mount}");
                Assert.All(res.Bolts, bg => Assert.Equal(3, bg.DistX.Count));
            }
            else
            {
                Assert.Empty(mntPlates);
            }
        }

        [Theory]
        [InlineData(RailingAssemblyMode.SubAssemblyToStringer)]
        [InlineData(RailingAssemblyMode.IndependentAssembly)]
        [InlineData(RailingAssemblyMode.WeldedToStringer)]
        public void AllAssemblyModes_WireAssemblyGroupsProperly(RailingAssemblyMode asmMode)
        {
            var p = MakeBase(StairLayoutType.Straight);
            p.RailingAssemblyMode = asmMode;
            p.RailingMountType = RailingMountType.SideBoltedPlate;
            var res = StairGeometryEngine.Build(p);

            var railBeams = res.Beams.Where(b => IsRailingRole(b.Role)).ToList();
            Assert.True(railBeams.Count > 0);

            if (asmMode == RailingAssemblyMode.IndependentAssembly)
            {
                Assert.All(railBeams, b => Assert.Null(b.ParentAssemblyGroup));
                Assert.All(railBeams, b => Assert.StartsWith("RAILING_", b.AssemblyGroup));
            }
            else if (asmMode == RailingAssemblyMode.SubAssemblyToStringer)
            {
                Assert.Contains(railBeams, b => b.IsGroupMainPart && b.ParentAssemblyGroup == "STRINGER" && b.ConnectAsSubAssembly);
            }
            else
            {
                Assert.All(railBeams, b => Assert.Equal("STRINGER", b.AssemblyGroup));
            }
        }

        [Theory]
        [InlineData("D42.4*3.2", 42.4)]
        [InlineData("CHS42.4*3.2", 42.4)]
        [InlineData("RO33.7*2.6", 33.7)]
        [InlineData("RD16", 16.0)]
        public void ProfileDimensionParser_ParsesPipeOuterDiameterAsBothHeightAndWidth(string prof, double expectedDia)
        {
            double h, w;
            ProfileDimensionParser.Parse(prof, out h, out w);
            Assert.Equal(expectedDia, h, 4);
            Assert.Equal(expectedDia, w, 4);
        }

        [Fact]
        public void PlateStraight_TopBasePlate_LiftsStanchionOntoStringerTopEdge()
        {
            var p = MakeBase(StairLayoutType.Straight);
            p.StringerType = StringerType.PlateStraight;
            p.PlateTopMargin = 50.0;
            p.RailingMountType = RailingMountType.TopBasePlate;
            p.RailingMountPlateThickness = 10.0;

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            double cosA = Math.Cos(res.SlopeAngleDeg * Math.PI / 180.0);
            double expectedLift = 50.0 / cosA;

            var firstPost = res.Beams.Where(b => b.Role == BeamRole.RailingPost).OrderBy(b => b.Start.X).First();
            Assert.NotNull(firstPost.StartFitting);
            // Ilk riht seviyesi = res.RiserHeight; dikme tabani = RiserHeight + topEdgeLift + mpThk
            Assert.True(firstPost.StartFitting.Origin.Z >= res.RiserHeight + expectedLift + 9.5,
                $"Expected lifted base >= {res.RiserHeight + expectedLift + 10.0}, got {firstPost.StartFitting.Origin.Z}");
        }

        [Fact]
        public void LeftOnly_WithTopLandingBothSides_GeneratesOppositeTopLandingRailing()
        {
            var p = MakeBase(StairLayoutType.Straight);
            p.TopLandingEnabled = true;
            p.TopLandingLength = 1000.0;
            p.RailingSide = RailingSideMode.LeftOnly;
            p.RailingTopLandingSides = 2; // Both sides on top landing

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.Contains(res.Beams, b => b.Role == BeamRole.RailingPost && b.AssemblyGroup == "RAILING_L");
            Assert.Contains(res.Beams, b => b.Role == BeamRole.RailingPost && b.AssemblyGroup == "RAILING_R");
        }

        [Fact]
        public void SideBoltedPlate_On90Turn_UsesHorizontalBoltAxisForAllFlights()
        {
            var p = MakeBase(StairLayoutType.Turn90LandingRight);
            p.RailingMountType = RailingMountType.SideBoltedPlate;
            p.StringerProfile = "UPN200"; // box sections are welded, not bolted
            p.RailingBoltMode = BoltCreationMode.BoltsAndHoles;
            p.StringerBottomConn = StringerBottomConnType.None;
            p.StringerTopConn = StringerTopConnType.None;

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.True(res.Bolts.Count >= 6);
            // Her iki kolda da civata ekseni yatay (dZ == 0) olmali -> Rotation.Front daima plakaya dik deler
            Assert.All(res.Bolts, bg => Assert.Equal(0.0, Math.Abs(bg.SecondPosition.Z - bg.FirstPosition.Z), 4));
        }

        [Fact]
        public void RailingZeroOffsetsAndDrop_ProduceValidGeometryWithoutBarriers()
        {
            var p = MakeBase(StairLayoutType.Straight);
            p.RailingMountType = RailingMountType.SideBoltedPlate;
            p.RailingSideOffset = 0.0;
            p.RailingPostDrop = 0.0;
            p.RailingEndExtension = 0.0;
            p.RailingStartEndStyle = RailingEndStyle.HorizontalExtension;
            p.RailingTopEndStyle = RailingEndStyle.HorizontalExtension;

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.Contains(res.Beams, b => b.Role == BeamRole.RailingPost);
            Assert.Contains(res.Beams, b => b.Role == BeamRole.RailingHandrail);
        }
    }
}
