using System;
using System.Linq;
using StairCore.Engines;
using StairCore.Models;
using Xunit;

namespace StairCore.Tests
{
    public class RailingV2Tests
    {
        private static StairParameters BasePro(StairLayoutType layout = StairLayoutType.Straight)
        {
            return new StairParameters
            {
                LayoutType = layout,
                StringerType = StringerType.PlateStraight,
                TreadType = TreadType.FramedWithStiffeners,
                StartElevation = 0,
                EndElevation = 3000,
                RiserCount = 16,
                StairWidth = 1100,
                Going = 280,
                FirstFlightRisers = 8,
                LandingLength = 1100,
                FlightGap = 200,
                RailingLeftConfig = RailingSideConfig.FullGuardrail,
                RailingRightConfig = RailingSideConfig.FullGuardrail
            };
        }

        [Fact]
        public void IndependentLeftRight_FullGuardrailAndWallHandrailOnly()
        {
            var p = BasePro(StairLayoutType.Straight);
            p.RailingLeftConfig = RailingSideConfig.FullGuardrail;
            p.RailingRightConfig = RailingSideConfig.WallHandrailOnly;

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);

            // Sol tarafta dikme + kupeste, sag tarafta dikme YOK ama duvar dirsegi + duvar flansi + kupeste VAR
            Assert.Contains(res.Beams, b => b.Role == BeamRole.RailingPost && b.AssemblyGroup == "RAILING_L");
            Assert.DoesNotContain(res.Beams, b => b.Role == BeamRole.RailingPost && b.AssemblyGroup == "RAILING_R");
            Assert.Contains(res.Beams, b => b.Role == BeamRole.RailingHandrail && b.AssemblyGroup == "RAILING_R");
            Assert.Contains(res.Beams, b => b.Role == BeamRole.RailingBracket && b.Name == "DUVAR_DIRSEK" && b.AssemblyGroup == "RAILING_R");
            Assert.Contains(res.Plates, pl => pl.Name == "DUVAR_FLANS" && pl.AssemblyGroup == "RAILING_R");
        }

        [Theory]
        [InlineData(RailingTransitionMode.SlopeIntersection)]
        [InlineData(RailingTransitionMode.VerticalGooseneck)]
        [InlineData(RailingTransitionMode.UniformHeight)]
        public void AllThreeLandingTransitions_GenerateCleanHandrails(RailingTransitionMode mode)
        {
            var p = BasePro(StairLayoutType.StraightWithLanding);
            p.RailingFlightHeight = 950;
            p.RailingLandingHeight = 1100;
            p.RailingTransitionMode = mode;

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            var hrs = res.Beams.Where(b => b.Role == BeamRole.RailingHandrail && b.AssemblyGroup == "RAILING_L").ToList();
            Assert.True(hrs.Count >= 3);
            if (mode == RailingTransitionMode.VerticalGooseneck)
            {
                // Deveboynunda dikey gecis parcasi olmali (dX ~ 0, dY ~ 0, dZ > 50)
                Assert.Contains(hrs, b => Math.Abs(b.End.X - b.Start.X) < 1.0 && Math.Abs(b.End.Y - b.Start.Y) < 1.0 && Math.Abs(b.End.Z - b.Start.Z) > 50.0);
            }
        }

        [Theory]
        [InlineData(RailingPostSpacingMode.MaxSpacingEqual)]
        [InlineData(RailingPostSpacingMode.FixedCountPerRun)]
        [InlineData(RailingPostSpacingMode.EveryNTreads)]
        [InlineData(RailingPostSpacingMode.ManualSpacingList)]
        public void AllFourPostSpacingModes_GenerateExpectedStanchions(RailingPostSpacingMode mode)
        {
            var p = BasePro(StairLayoutType.Straight);
            p.RailingRightConfig = RailingSideConfig.None;
            p.RailingPostSpacingMode = mode;
            p.RailingFixedPostCount = 5;
            p.RailingPostEveryNTreads = 3;
            p.RailingPostSpacingList = "200 2*1000 200";

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            var posts = res.Beams.Where(b => b.Role == BeamRole.RailingPost).ToList();
            if (mode == RailingPostSpacingMode.FixedCountPerRun)
                Assert.Equal(5, posts.Count);
            else
                Assert.True(posts.Count >= 3);
        }

        [Fact]
        public void TwinFlatBar_EmitsDoublePostsAndSpacerBlocks()
        {
            var pSingle = BasePro(StairLayoutType.Straight);
            pSingle.RailingRightConfig = RailingSideConfig.None;
            pSingle.RailingPostStyle = RailingPostStyle.SingleProfile;
            int singleCount = StairGeometryEngine.Build(pSingle).Beams.Count(b => b.Role == BeamRole.RailingPost);

            var pTwin = BasePro(StairLayoutType.Straight);
            pTwin.RailingRightConfig = RailingSideConfig.None;
            pTwin.RailingPostStyle = RailingPostStyle.TwinFlatBar;
            pTwin.RailingPostProfile = "PL10*50";
            pTwin.RailingTwinGap = 20;
            var resTwin = StairGeometryEngine.Build(pTwin);

            int twinCount = resTwin.Beams.Count(b => b.Role == BeamRole.RailingPost);
            int spacers = resTwin.Beams.Count(b => b.Role == BeamRole.RailingBracket && b.Name.EndsWith("_TKZ"));
            Assert.Equal(singleCount * 2, twinCount);
            Assert.True(spacers >= singleCount * 2);
        }

        [Fact]
        public void SideBoltedPlate_DrillsRealStringerHostPartTag()
        {
            var p = BasePro(StairLayoutType.Straight);
            p.StringerType = StringerType.PlateSawtooth;
            p.RailingMountType = RailingMountType.SideBoltedPlate;
            p.RailingBoltMode = BoltCreationMode.BoltsAndHoles;
            p.StringerBottomConn = StringerBottomConnType.None;
            p.StringerTopConn = StringerTopConnType.None;

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.True(res.Bolts.Count >= 6);
            // Civatalar gercek limon sacini (STR_PL_*) SecondaryPartTag olarak hedeflemeli!
            Assert.Contains(res.Bolts, bg => bg.SecondaryPartTag != null && bg.SecondaryPartTag.StartsWith("STR_PL_"));
        }

        [Fact]
        public void SideBracketAngle_And_TopBasePlateEscutcheonCover_EmitExpectedParts()
        {
            var pAng = BasePro(StairLayoutType.Straight);
            pAng.RailingMountType = RailingMountType.SideBracketAngle;
            var rAng = StairGeometryEngine.Build(pAng);
            Assert.Contains(rAng.Beams, b => b.Role == BeamRole.RailingBracket && b.Name.EndsWith("_KS"));

            var pCov = BasePro(StairLayoutType.Straight);
            pCov.RailingMountType = RailingMountType.TopBasePlate;
            pCov.RailingTopBaseCover = true;
            var rCov = StairGeometryEngine.Build(pCov);
            Assert.Contains(rCov.Plates, pl => pl.Name.EndsWith("_ROZET"));
        }

        [Fact]
        public void ButtBetweenPosts_TrimsMidRailsShorterThanPostSpan()
        {
            var p = BasePro(StairLayoutType.Straight);
            p.RailingRightConfig = RailingSideConfig.None;
            p.RailingPostProfile = "P50*50*3";
            p.RailingRailMountStyle = RailingRailMountStyle.ButtBetweenPosts;
            p.RailingBottomRailEnabled = true;
            p.RailingMidHeightsList = "250 550 800";

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            var posts = res.Beams.Where(b => b.Role == BeamRole.RailingPost).ToList();
            var midRails = res.Beams.Where(b => b.Role == BeamRole.RailingMidRail).ToList();
            var botRails = res.Beams.Where(b => b.Role == BeamRole.RailingBottomRail).ToList();

            Assert.Equal((posts.Count - 1) * 3, midRails.Count);
            Assert.Equal(posts.Count - 1, botRails.Count);
            Assert.All(midRails, r => Assert.NotNull(r.StartFitting));
        }

        [Fact]
        public void GrabRail_ClosedLoopReturn_And_EndCaps_GenerateExpectedParts()
        {
            var p = BasePro(StairLayoutType.Straight);
            p.RailingGrabRailEnabled = true;
            p.RailingStartEndStyle = RailingEndStyle.ClosedLoopReturn;
            p.RailingTopEndStyle = RailingEndStyle.HorizontalExtension;
            p.RailingEndCapsEnabled = true;

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.Contains(res.Beams, b => b.Role == BeamRole.RailingGrabRail);
            Assert.Contains(res.Beams, b => b.Role == BeamRole.RailingBracket && b.Name == "KP_DIRSEK");
            Assert.Contains(res.Plates, pl => pl.Name == "UC_TAPA");
        }

        [Fact]
        public void StepMountedBalusters_GeneratesExactCountPerTread()
        {
            var p = BasePro(StairLayoutType.Straight);
            p.RailingRightConfig = RailingSideConfig.None;
            p.RailingInfill = RailingInfillType.StepMountedBalusters;
            p.RailingBalustersPerStep = 2;

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            int balCount = res.Beams.Count(b => b.Role == BeamRole.RailingBaluster);
            Assert.Equal(res.TreadCount * 2, balCount);
        }

        [Fact]
        public void FramedMeshPanel_And_GlassPanel_GenerateFramesPanelsAndClamps()
        {
            var pMesh = BasePro(StairLayoutType.Straight);
            pMesh.RailingRightConfig = RailingSideConfig.None;
            pMesh.RailingInfill = RailingInfillType.FramedMeshPanel;
            var rMesh = StairGeometryEngine.Build(pMesh);
            Assert.True(rMesh.Success);
            Assert.Contains(rMesh.Beams, b => b.Role == BeamRole.RailingPanelFrame);
            Assert.Contains(rMesh.Plates, pl => pl.Name == "KASET_PANEL");
            Assert.Contains(rMesh.Beams, b => b.Role == BeamRole.RailingBracket && b.Name == "PANEL_KULAK");

            var pGlass = BasePro(StairLayoutType.Straight);
            pGlass.RailingRightConfig = RailingSideConfig.None;
            pGlass.RailingInfill = RailingInfillType.GlassPanel;
            pGlass.RailingPanelThickness = 12.0;
            pGlass.RailingPanelMaterial = "GLASS";
            var rGlass = StairGeometryEngine.Build(pGlass);
            Assert.True(rGlass.Success);
            var glassPlates = rGlass.Plates.Where(pl => pl.Name == "CAM_PANEL").ToList();
            Assert.True(glassPlates.Count >= 2);
            Assert.All(glassPlates, gp => { Assert.Equal(12.0, gp.Thickness, 4); Assert.Equal("GLASS", gp.Material); });
            Assert.Equal(glassPlates.Count * 4, rGlass.Beams.Count(b => b.Name == "CAM_KLIPS"));
        }
    }
}
