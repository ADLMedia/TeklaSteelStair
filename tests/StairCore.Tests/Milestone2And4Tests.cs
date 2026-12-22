using System;
using System.Linq;
using StairCore.Engines;
using StairCore.Models;
using Xunit;

namespace StairCore.Tests
{
    public class Milestone2And4Tests
    {
        private static StairParameters BaseParams()
        {
            return new StairParameters
            {
                UseCustomElevations = true,
                StartElevation = 0,
                EndElevation = 3000,
                AutoRiserCount = false,
                RiserCount = 16,
                FirstFlightRisers = 8,
                StairWidth = 1000,
                Going = 260,
                LandingLength = 1100,
                FlightGap = 150,
                TreadStiffenerCount = 2,
                StringerType = StringerType.Monocoque,
                SupportType = SupportType.ProfilePedestal,
                TreadCornerType = CornerJointType.Butt,
                LandingCornerType = CornerJointType.Butt,
                LandingPlateEnabled = true,
                TopLandingPlateEnabled = true
            };
        }

        [Theory]
        [InlineData(StairLayoutType.Turn90LandingRight, -1)]
        [InlineData(StairLayoutType.Turn90LandingLeft, 1)]
        public void Turn90Landing_HasTwoPerpendicularFlightsAndLanding(StairLayoutType layout, int expectedSign)
        {
            var p = BaseParams();
            p.LayoutType = layout;
            var plan = LayoutEngine.Compute(p, RiserCalculator.Calculate(p));
            Assert.Equal(2, plan.Flights.Count);
            Assert.NotNull(plan.Landing);
            Assert.Equal(expectedSign, plan.Landing.TurnSign);
            Assert.Equal(1.0, plan.Flights[0].DirX.X, 6);
            Assert.Equal(expectedSign, plan.Flights[1].DirX.Y, 6);
            Assert.Equal(0.0, plan.Flights[1].DirX.X, 6);

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.Empty(res.Warnings);
            Assert.Contains(res.Plates, pl => pl.AssemblyGroup == "LANDING");
            // Kesintisiz sasi zinciri: 1. kol + yatay ara sahanlik segmentleri + 2. kol (>= 4 segment)
            var strs = res.Beams.Where(b => b.Role == BeamRole.Stringer).ToList();
            Assert.True(strs.Count >= 3);
            // Bitisik segmentler ortak 3B dugumde ayni CrankedMiter Fitting duzlemini paylasir
            for (int i = 0; i < strs.Count - 1; i++)
            {
                Assert.NotNull(strs[i].EndFitting);
                Assert.NotNull(strs[i + 1].StartFitting);
                Assert.True(strs[i].EndFitting.Origin.DistanceTo(strs[i + 1].StartFitting.Origin) < 1e-4);
            }
        }

        [Theory]
        [InlineData(StairLayoutType.Turn90Winder3Right, 3)]
        [InlineData(StairLayoutType.Turn90Winder3Left, 3)]
        [InlineData(StairLayoutType.Turn90Winder4Right, 4)]
        [InlineData(StairLayoutType.Turn90Winder4Left, 4)]
        public void Turn90Winder_SectorAnglesSumTo90_AndPolygonsStayInsideCornerBox(StairLayoutType layout, int wCount)
        {
            var p = BaseParams();
            p.LayoutType = layout;
            var plan = LayoutEngine.Compute(p, RiserCalculator.Calculate(p));
            Assert.Null(plan.Landing);
            Assert.Equal(wCount, plan.Winders.Count);
            Assert.Equal(90.0, plan.Winders.Sum(w => w.SectorAngleDeg), 6);

            double xBox0 = plan.Flights[0].RunLength;
            double xBox1 = xBox0 + p.StairWidth;
            foreach (var w in plan.Winders)
            {
                Assert.True(w.Polygon.Count >= 3 && w.Polygon.Count <= 4);
                foreach (var pt in w.Polygon)
                {
                    Assert.InRange(pt.X, xBox0 - 0.01, xBox1 + 0.01);
                    Assert.InRange(pt.Y, -p.StairWidth / 2.0 - 0.01, p.StairWidth / 2.0 + 0.01);
                }
            }

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.Empty(res.Warnings);
        }

        [Theory]
        [InlineData(StairLayoutType.Turn180LandingRight, -1)]
        [InlineData(StairLayoutType.Turn180LandingLeft, 1)]
        public void Turn180UStair_HasMandatoryLandingAndOppositeParallelFlights(StairLayoutType layout, int turnSign)
        {
            var p = BaseParams();
            p.LayoutType = layout;
            var plan = LayoutEngine.Compute(p, RiserCalculator.Calculate(p));
            Assert.NotNull(plan.Landing);
            Assert.True(plan.Landing.Is180);
            Assert.Equal(2, plan.Flights.Count);
            // 1. kol +X, 2. kol -X
            Assert.Equal(1.0, plan.Flights[0].DirX.X, 6);
            Assert.Equal(-1.0, plan.Flights[1].DirX.X, 6);
            // Sahanlik genisligi = 2W + Gap
            Assert.Equal(2 * p.StairWidth + p.FlightGap, plan.Landing.MaxY - plan.Landing.MinY, 6);
            Assert.Equal(turnSign * (p.StairWidth + p.FlightGap), plan.Flights[1].Origin.Y, 6);

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.Empty(res.Warnings);
        }

        [Fact]
        public void DualcoqueStringer_CreatesTwoSymmetricStringersAtEdgeOffset()
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Straight;
            p.StringerType = StringerType.Dualcoque;
            p.StringerEdgeOffset = 150.0;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            var strs = res.Beams.Where(b => b.Role == BeamRole.Stringer).OrderBy(b => b.Start.Y).ToList();
            Assert.Equal(2, strs.Count);
            Assert.Equal(-350.0, strs[0].Start.Y, 6);
            Assert.Equal(350.0, strs[1].Start.Y, 6);
        }

        [Theory]
        [InlineData(StringerType.PlateStraight)]
        [InlineData(StringerType.PlateSawtooth)]
        public void PlateStringers_GenerateLeftAndRightContourPlates(StringerType st)
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Straight;
            p.StringerType = st;
            p.PlateThickness = 12.0;
            p.PlateWaistHeight = 250.0;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.DoesNotContain(res.Beams, b => b.Role == BeamRole.Stringer);
            var plates = res.Plates.Where(pl => pl.AssemblyGroup == "STRINGER").OrderBy(pl => pl.Points[0].Y).ToList();
            Assert.Equal(2, plates.Count);
            Assert.Equal(-(p.StairWidth / 2.0 + 6.0), plates[0].Points[0].Y, 6);
            Assert.Equal(+(p.StairWidth / 2.0 + 6.0), plates[1].Points[0].Y, 6);
            if (st == StringerType.PlateSawtooth)
                Assert.True(plates[0].Points.Count >= res.TreadCount * 2 + 2);
        }

        [Fact]
        public void UBentPlateTreads_HaveZeroBendRadius_AndProperFlightRotations_On90DegreeTurn()
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Turn90LandingRight;
            p.TreadType = TreadType.UBentPlate;
            p.UBentThickness = 4.0;
            p.UBentFrontLip = 40.0;
            p.UBentBackLip = 45.0;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.Equal(res.TreadCount, res.PolyBeams.Count);

            // Flight 1 (XZ plane, +X) -> Rotation.Front; Flight 2 (YZ plane, -Y) -> Rotation.Top
            int f1Count = 7; // FirstFlightRisers=8 -> 7 treads
            for (int i = 0; i < res.PolyBeams.Count; i++)
            {
                var pb = res.PolyBeams[i];
                Assert.Equal(4, pb.Points.Count);
                Assert.Equal("PL4*1000", pb.Profile);
                // Sifir kose radyusu (20mm radius eklentisi kaldirildi)
                Assert.All(pb.Points, pt => Assert.Equal(0.0, pt.RoundingRadius, 6));
                Assert.Equal(i < f1Count ? ProfileRotation.Front : ProfileRotation.Top, pb.Rotation);
                Assert.Null(pb.ParentAssemblyGroup);
                Assert.False(pb.ConnectAsSubAssembly);
                Assert.False(pb.ConnectAsSiteWeld);
            }
        }

        [Fact]
        public void AllCombinations_BuildWithoutErrors()
        {
            foreach (StairLayoutType l in Enum.GetValues(typeof(StairLayoutType)))
            foreach (StringerType s in Enum.GetValues(typeof(StringerType)))
            foreach (TreadType t in Enum.GetValues(typeof(TreadType)))
            {
                var p = BaseParams();
                p.LayoutType = l;
                p.StringerType = s;
                p.TreadType = t;
                var res = StairGeometryEngine.Build(p);
                Assert.True(res.Success, $"Failed for {l} / {s} / {t}: {string.Join("; ", res.Errors)}");
                Assert.True(res.Beams.Count + res.Plates.Count + res.PolyBeams.Count > 0);
            }
        }

        [Theory]
        [InlineData(StairLayoutType.Turn90LandingRight, 200.0)]
        [InlineData(StairLayoutType.Turn90LandingLeft, 1650.0)]
        [InlineData(StairLayoutType.Turn180LandingRight, 200.0)]
        [InlineData(StairLayoutType.Turn180LandingLeft, 1400.0)]
        public void LandingLength_IsRespectedLiterally_WithoutMinimumClamp(StairLayoutType layout, double ls)
        {
            var p = BaseParams();
            p.LayoutType = layout;
            p.LandingLength = ls;
            var plan = LayoutEngine.Compute(p, RiserCalculator.Calculate(p));
            Assert.NotNull(plan.Landing);
            Assert.Equal(ls, plan.Landing.MaxX - plan.Landing.MinX, 6);
        }

        [Theory]
        [InlineData(StringerType.PlateStraight)]
        [InlineData(StringerType.PlateSawtooth)]
        public void PlateStringer_BottomEdge_IsStrictlyParallelToFlightSlope_AndRespectsCustomValues(StringerType st)
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Straight;
            p.StringerType = st;
            p.PlateThickness = 2.5;
            p.PlateWidth = 280.0;
            p.PlateTopMargin = 45.0;
            p.PlateWaistHeight = 50.0;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            double expectedSlope = res.RiserHeight / res.ActualGoing;

            var plates = res.Plates.Where(pl => pl.AssemblyGroup == "STRINGER").ToList();
            Assert.Equal(2, plates.Count);
            Assert.Equal(2.5, plates[0].Thickness, 6);

            // Alt egimli kenar noktasi: z == 0 kirilimi -> (run, zBotAtRun)
            var pts = plates[0].Points;
            // pts[0] = (x0, 0), pts[1] = (xFloor, 0), pts[2] = (run, zBotAtRun)
            double dx = pts[2].X - pts[1].X;
            double dz = pts[2].Z - pts[1].Z;
            Assert.True(dx > 10.0);
            Assert.Equal(expectedSlope, dz / dx, 6);

            if (st == StringerType.PlateStraight)
            {
                // Ust egimli kenar da tam expectedSlope acisinda
                double dxTop = pts[3].X - pts[4].X;
                double dzTop = pts[3].Z - pts[4].Z;
                Assert.Equal(expectedSlope, dzTop / dxTop, 6);
            }
        }

        [Theory]
        [InlineData(StairLayoutType.Straight)]
        [InlineData(StairLayoutType.Turn90LandingRight)]
        [InlineData(StairLayoutType.Turn180LandingLeft)]
        public void TopLandingEnabled_GeneratesOuterBoundaryFrameAndCoverAtFinalElevation(StairLayoutType layout)
        {
            var p = BaseParams();
            p.LayoutType = layout;
            p.TopLandingEnabled = true;
            p.TopLandingLength = 1250.0;
            p.TopLandingPlateEnabled = true;
            p.TopLandingPlateThickness = 6.0;
            p.TopLandingPlateEdgeGap = 10.0;
            p.TopLandingStiffCount = 3;
            p.TopLandingStiffDir = StiffenerDirection.VerticalY;
            p.TopLandingFrameProfile = "PL12*200";
            p.TopLandingClass = "99";
            p.TopLandingPlateClass = "88";
            p.TopLandingPlatePartPrefix = "UPL";

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            var topBeams = res.Beams.Where(b => b.AssemblyGroup == "TOP_LANDING").ToList();
            Assert.Equal(7, topBeams.Count); // 4 frame + 3 stiffeners
            Assert.All(topBeams, b => Assert.Equal(res.TotalRise - 6.0, b.Start.Z, 6));
            Assert.All(topBeams, b => Assert.Equal(BeamDepth.Behind, b.DepthPosition));
            Assert.Equal("PL12*200", topBeams.First(b => b.Role == BeamRole.LandingFront).Profile);
            Assert.Equal("99", topBeams.First(b => b.Role == BeamRole.LandingFront).Class);

            var topPlate = res.Plates.Single(pl => pl.AssemblyGroup == "TOP_LANDING");
            Assert.Equal(res.TotalRise, topPlate.Points[0].Z, 6);
            Assert.Equal(6.0, topPlate.Thickness, 6);
            Assert.Equal("88", topPlate.Class);
            Assert.Equal("UPL", topPlate.PartPrefix);
        }

        [Fact]
        public void Miter45_AppliesAllFourCornerFittings_OnTreadsAndLandings()
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Turn90LandingRight;
            p.TreadCornerType = CornerJointType.Miter45;
            p.LandingCornerType = CornerJointType.Miter45;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);

            var t1Frame = res.Beams.Where(b => b.AssemblyGroup == "TREAD_1" && b.Role != BeamRole.TreadStiffener).ToList();
            Assert.Equal(4, t1Frame.Count);
            Assert.All(t1Frame, b =>
            {
                Assert.True(b.IsMitered);
                Assert.NotNull(b.StartFitting);
                Assert.NotNull(b.EndFitting);
            });

            var landFrame = res.Beams.Where(b => b.AssemblyGroup == "LANDING" && b.Role != BeamRole.LandingStiffener).ToList();
            Assert.Equal(4, landFrame.Count);
            Assert.All(landFrame, b =>
            {
                Assert.True(b.IsMitered);
                Assert.NotNull(b.StartFitting);
                Assert.NotNull(b.EndFitting);
            });
        }

        [Fact]
        public void WinderStiffeners_DefaultVerticalY_AreParallelToY_AndInsideCornerBox()
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Turn90Winder3Right;
            p.WinderStiffDir = StiffenerDirection.VerticalY;
            p.TreadStiffenerCount = 2;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);

            var winderStiffs = res.Beams.Where(b => b.PartPrefix == "K" && b.Role == BeamRole.Generic).ToList();
            Assert.True(winderStiffs.Count > 0);
            foreach (var st in winderStiffs)
            {
                // Dikey Y: Start.X == End.X, Start.Y != End.Y
                Assert.Equal(st.Start.X, st.End.X, 5);
                Assert.True(Math.Abs(st.End.Y - st.Start.Y) > 20.0);
                Assert.NotNull(st.StartFitting);
                Assert.NotNull(st.EndFitting);
            }
        }

        [Fact]
        public void TreadCoverPlate_ShiftsFrameDown_AndRespectsEdgeGap()
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Straight;
            p.TreadCoverEnabled = true;
            p.TreadCoverThickness = 5.0;
            p.TreadCoverEdgeGap = 8.0;
            p.TreadCoverClass = "77";
            p.TreadCoverName = "KAPAK";
            p.TreadCoverPartPrefix = "KP";
            p.TreadCoverPartStart = 5;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);

            var t1Beams = res.Beams.Where(b => b.AssemblyGroup == "TREAD_1").ToList();
            Assert.All(t1Beams, b => Assert.Equal(res.RiserHeight - 5.0, b.Start.Z, 6));

            var cover = res.Plates.Single(pl => pl.AssemblyGroup == "TREAD_1");
            Assert.Equal(5.0, cover.Thickness, 6);
            Assert.Equal("77", cover.Class);
            Assert.Equal("KAPAK", cover.Name);
            Assert.Equal("KP", cover.PartPrefix);
            Assert.Equal(5, cover.PartStartNumber);
            Assert.Equal(res.RiserHeight, cover.Points[0].Z, 6);
            Assert.Equal(-p.TreadNosing + 8.0, cover.Points.Min(pt => pt.X), 6);
            Assert.Equal(res.ActualGoing - 8.0, cover.Points.Max(pt => pt.X), 6);
            Assert.Equal(-p.StairWidth / 2.0 + 8.0, cover.Points.Min(pt => pt.Y), 6);
            Assert.Equal(p.StairWidth / 2.0 - 8.0, cover.Points.Max(pt => pt.Y), 6);
        }

        [Fact]
        public void StraightWithLanding_HasTwoCollinearFlights_MidLanding_AndContinuousCrankedStringer()
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.StraightWithLanding;
            p.StringerType = StringerType.Monocoque;
            p.StringerJointType = StringerJointType.CrankedMiter;
            var plan = LayoutEngine.Compute(p, RiserCalculator.Calculate(p));
            Assert.Equal(2, plan.Flights.Count);
            Assert.NotNull(plan.Landing);
            Assert.True(plan.Landing.IsStraightLanding);
            Assert.Equal(1.0, plan.Flights[1].DirX.X, 6);
            Assert.Equal(plan.Landing.MaxX, plan.Flights[1].Origin.X, 6);

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.Contains(res.Plates, pl => pl.AssemblyGroup == "LANDING");
            var strs = res.Beams.Where(b => b.Role == BeamRole.Stringer).ToList();
            Assert.True(strs.Count >= 3);
            for (int i = 0; i < strs.Count - 1; i++)
                Assert.True(strs[i].EndFitting.Origin.DistanceTo(strs[i + 1].StartFitting.Origin) < 1e-4);
        }

        [Fact]
        public void MidLanding90_DualcoqueZeroOffset_PreservesExactFlightSlope_AndUniformLandingElevation()
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Turn90LandingRight;
            p.StringerType = StringerType.Dualcoque;
            p.StringerEdgeOffset = 0.0;
            p.StringerJointType = StringerJointType.CrankedMiter;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            double slope = res.RiserHeight / res.ActualGoing;

            var strs = res.Beams.Where(b => b.Role == BeamRole.Stringer).ToList();
            // Her iki ray icin: egimli segmentlerin egimi tam h/G, yatay segmentler ayni Z
            var horizZ = new System.Collections.Generic.List<double>();
            foreach (var b in strs)
            {
                double dx = Math.Sqrt(Math.Pow(b.End.X - b.Start.X, 2) + Math.Pow(b.End.Y - b.Start.Y, 2));
                double dz = b.End.Z - b.Start.Z;
                if (dx < 1e-6) continue;
                double sl = dz / dx;
                if (Math.Abs(sl) < 1e-6) horizZ.Add(Math.Round(b.Start.Z, 3));
                else Assert.Equal(slope, sl, 6);
            }
            Assert.True(horizZ.Count > 0);
            Assert.Single(horizZ.Distinct());
        }

        [Theory]
        [InlineData(TreadType.UBentPlate)]
        [InlineData(TreadType.FramedWithStiffeners)]
        public void SupportZGap_LowersSeatGussetAndPedestalTop(TreadType tt)
        {
            double top0, top1;
            foreach (var sup in new[] { SupportType.SeatGussetPlate, SupportType.ProfilePedestal })
            {
                var p = BaseParams();
                p.LayoutType = StairLayoutType.Straight;
                p.StringerType = StringerType.Monocoque;
                p.SupportType = sup;
                p.TreadType = tt;
                p.SupportZGap = 0.0;
                var r0 = StairGeometryEngine.Build(p);
                p.SupportZGap = 3.0;
                var r1 = StairGeometryEngine.Build(p);
                if (sup == SupportType.SeatGussetPlate)
                {
                    top0 = r0.Plates.Where(pl => pl.AssemblyGroup == "STRINGER").Max(pl => pl.Points.Max(pt => pt.Z));
                    top1 = r1.Plates.Where(pl => pl.AssemblyGroup == "STRINGER").Max(pl => pl.Points.Max(pt => pt.Z));
                }
                else
                {
                    top0 = r0.Beams.Where(b => b.Role == BeamRole.Pedestal).Max(b => b.EndFitting.Origin.Z);
                    top1 = r1.Beams.Where(b => b.Role == BeamRole.Pedestal).Max(b => b.EndFitting.Origin.Z);
                }
                Assert.Equal(3.0, top0 - top1, 6);
                Assert.Equal(3.0, r1.SupportZGap, 6);
            }
        }

        [Theory]
        [InlineData(StairLayoutType.Straight)]
        [InlineData(StairLayoutType.Turn90LandingRight)]
        [InlineData(StairLayoutType.StraightWithLanding)]
        public void TopEndPoint_IsAtTotalRise_AndMatchesExit(StairLayoutType layout)
        {
            var p = BaseParams();
            p.LayoutType = layout;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            Assert.Equal(res.TotalRise, res.TopEndPoint.Z, 6);

            p.TopLandingEnabled = true;
            p.TopLandingLength = 700.0;
            var res2 = StairGeometryEngine.Build(p);
            Assert.True(res2.Success);
            var plan = LayoutEngine.Compute(p, RiserCalculator.Calculate(p));
            Assert.Equal(plan.TopLanding.ExitCenter.X, res2.TopEndPoint.X, 6);
            Assert.Equal(plan.TopLanding.ExitCenter.Y, res2.TopEndPoint.Y, 6);
        }

        [Fact]
        public void Dualcoque_SeatGussetPlate_SupportsLargeChamferOver20mm_AndEdgeToleranceGap()
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Straight;
            p.StringerType = StringerType.Dualcoque;
            p.SupportType = SupportType.SeatGussetPlate;
            p.TreadType = TreadType.UBentPlate;
            p.UBentThickness = 10.0;
            p.UBentFrontLip = 40.0;
            p.UBentBackLip = 40.0;
            p.TreadNosing = 0.0;
            p.SeatPlateThickness = 10.0;
            p.SeatPlateChamfer = 25.0; // > 20mm! (backVertH = 30mm -> 25mm serbestce atanmali)
            p.SeatPlateGap = 3.0;      // kesim toleransi 3mm
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);

            Assert.DoesNotContain(res.Beams, b => b.Role == BeamRole.Pedestal);
            var seatPlates = res.Plates.Where(pl => pl.AssemblyGroup == "STRINGER").ToList();
            Assert.Equal(res.TreadCount * 2, seatPlates.Count);
            var sp1 = seatPlates[0];
            Assert.Equal(10.0, sp1.Thickness, 6);
            // Kenar boslugu kontrolu: xFrontIn = 0 + 10 + 3 = 13, xBackIn = 260 - 10 - 3 = 247
            Assert.Equal(13.0, sp1.Points.Min(pt => pt.X), 6);
            Assert.Equal(247.0, sp1.Points.Max(pt => pt.X), 6);
            // Her iki ust kosede de tam 25mm pah atanmis olmali (eski %45 kisiti yok!)
            Assert.Equal(2, sp1.DetailedPoints.Count(dp => Math.Abs(dp.LineChamferSize - 25.0) < 1e-6));
        }

        [Fact]
        public void WinderStringer_IsContinuousCollinearChain_WithCrankedMiterCorner()
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Turn90Winder3Right;
            p.StringerType = StringerType.Monocoque;
            p.StringerJointType = StringerJointType.CrankedMiter;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);

            var strs = res.Beams.Where(b => b.Role == BeamRole.Stringer).ToList();
            // 1. kol + doner giris (+X) + doner cikis (-Y) + 2. kol = 4 kesintisiz segment
            Assert.Equal(4, strs.Count);
            // 1. kol ve doner giris tam Y = 0 ekseninde koliner olmali
            Assert.Equal(0.0, strs[0].EndFitting.Origin.Y, 6);
            Assert.Equal(0.0, strs[1].EndFitting.Origin.Y, 6);
            // Doner cikis ve 2. kol tam ayni X ekseninde koliner olmali
            Assert.Equal(strs[1].EndFitting.Origin.X, strs[2].EndFitting.Origin.X, 6);
            Assert.Equal(strs[2].EndFitting.Origin.X, strs[3].EndFitting.Origin.X, 6);
            // Tum ic birlesimler birebir ortak 3B noktada CrankedMiter Fitting paylasir
            for (int i = 0; i < strs.Count - 1; i++)
                Assert.True(strs[i].EndFitting.Origin.DistanceTo(strs[i + 1].StartFitting.Origin) < 1e-4);
        }

        [Fact]
        public void TopLanding_HasContinuousStringerUnderneath_AndCrankedKnee()
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Straight;
            p.StringerType = StringerType.Monocoque;
            p.StringerJointType = StringerJointType.CrankedMiter;
            p.TopLandingEnabled = true;
            p.TopLandingLength = 1000.0;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);

            var strs = res.Beams.Where(b => b.Role == BeamRole.Stringer).ToList();
            Assert.Equal(2, strs.Count); // Egimli kol + Yatay ust sahanlik sasisi
            Assert.True(strs[0].EndFitting.Origin.DistanceTo(strs[1].StartFitting.Origin) < 1e-4);
            // Yatay sasi ust sahanligin sonuna kadar uzanir
            Assert.Equal(res.TotalRun + 1000.0, strs[1].EndFitting.Origin.X, 4);
        }

        [Theory]
        [InlineData(ColumnPlacementMode.MidLanding, 2)]
        [InlineData(ColumnPlacementMode.TopEnd, 2)]
        [InlineData(ColumnPlacementMode.Both, 4)]
        public void SupportColumns_DropToBaseOffset_WithHorizontalFittings(ColumnPlacementMode mode, int expectedCols)
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Turn90LandingRight;
            p.TopLandingEnabled = true;
            p.TopLandingLength = 800.0;
            p.ColumnMode = mode;
            p.ColumnBaseOffset = -100.0;
            p.ColumnProfile = "P100*100*4";
            p.ColumnClass = "4";
            p.ColumnName = "KOLON";
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);

            var cols = res.Beams.Where(b => b.AssemblyGroup != null && b.AssemblyGroup.StartsWith("COLUMN_")).ToList();
            Assert.Equal(expectedCols, cols.Count);
            foreach (var c in cols)
            {
                Assert.Equal("P100*100*4", c.Profile);
                Assert.Equal("4", c.Class);
                Assert.Equal("KOLON", c.Name);
                Assert.NotNull(c.StartFitting);
                Assert.NotNull(c.EndFitting);
                Assert.Equal(-100.0, c.StartFitting.Origin.Z, 6);
                Assert.True(c.EndFitting.Origin.Z > c.StartFitting.Origin.Z + 100.0);
                Assert.Null(c.ParentAssemblyGroup);
                Assert.False(c.ConnectAsSubAssembly);
                Assert.False(c.ConnectAsSiteWeld);
            }
        }

        [Theory]
        [InlineData(250.0, 0.0)]
        [InlineData(300.0, 45.0)]
        [InlineData(280.0, -10.0)]
        public void PlateStraight_ExactPerpendicularWidth_AndTopProjection(double plateWidth, double topProj)
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Straight;
            p.StringerType = StringerType.PlateStraight;
            p.PlateThickness = 10.0;
            p.PlateWidth = plateWidth;
            p.PlateTopMargin = topProj;
            p.PlateStartStyle = PlateStartEndStyle.FloorCutPlumb;
            p.PlateEndStyle = PlateTopEndStyle.PlumbCut;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);

            double s = res.RiserHeight / res.ActualGoing;
            double cosA = Math.Cos(Math.Atan(s));
            var pts = res.Plates.First(pl => pl.AssemblyGroup == "STRINGER").Points;
            // Son iki nokta ust kenar: pts[n-2] = (run, zTopRun), pts[n-1] = (x0, zTop0)
            var topRun = pts[pts.Count - 2];
            var botRun = pts[pts.Count - 3];
            double perpWidth = (topRun.Z - botRun.Z) * cosA;
            Assert.Equal(plateWidth, perpWidth, 4);

            double zNoseAtRun = s * (topRun.X + p.TreadNosing) + res.RiserHeight;
            double perpTopProj = (topRun.Z - zNoseAtRun) * cosA;
            Assert.Equal(topProj, perpTopProj, 4);
        }

        [Theory]
        [InlineData(StairLayoutType.StraightWithLanding, StringerType.PlateStraight)]
        [InlineData(StairLayoutType.Turn90LandingRight, StringerType.PlateStraight)]
        [InlineData(StairLayoutType.Turn180LandingLeft, StringerType.PlateStraight)]
        [InlineData(StairLayoutType.Turn90LandingRight, StringerType.PlateSawtooth)]
        [InlineData(StairLayoutType.Turn180LandingLeft, StringerType.PlateSawtooth)]
        public void PlateStringer_LandingPlates_MatchFlightDepthSeamlessly(StairLayoutType layout, StringerType st)
        {
            var p = BaseParams();
            p.LayoutType = layout;
            p.StringerType = st;
            p.PlateThickness = 10.0;
            p.PlateWidth = 280.0;
            p.PlateTopMargin = 40.0;
            p.PlateWaistHeight = 100.0;
            p.TopLandingEnabled = true;
            p.TopLandingLength = 800.0;
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);

            var strPlates = res.Plates.Where(pl => pl.AssemblyGroup == "STRINGER").ToList();
            // 2 flights * 2 sides = 4; MidLanding = 2 (straight/90) or 3 (180); TopLanding = 2
            int expectedMin = (layout == StairLayoutType.Turn180LandingLeft) ? 9 : 8;
            Assert.Equal(expectedMin, strPlates.Count);

            if (st == StringerType.PlateStraight)
            {
                // Tum sahanlik ve ust sahanlik saclarinin dusey yuksekligi birebir PlateWidth (280 mm)
                var landPlates = strPlates.Skip(4).ToList();
                foreach (var lp in landPlates)
                {
                    double dz = lp.Points.Max(pt => pt.Z) - lp.Points.Min(pt => pt.Z);
                    Assert.Equal(280.0, dz, 4);
                }
            }
            else
            {
                // Sawtooth: sahanlik alt kotu 1. kolun bitis alt kotuyla tam hizali
                double s = res.RiserHeight / res.ActualGoing;
                double cosA = Math.Cos(Math.Atan(s));
                double expectedMinDepth = res.RiserHeight + p.PlateWaistHeight / cosA;
                var midLandPlate = strPlates[4];
                double dz = midLandPlate.Points.Max(pt => pt.Z) - midLandPlate.Points.Min(pt => pt.Z);
                Assert.Equal(expectedMinDepth, dz, 4);
            }
        }

        [Fact]
        public void PlateStringer_AllStartAndEndStyles_ProduceValidContours()
        {
            foreach (var st in new[] { StringerType.PlateStraight, StringerType.PlateSawtooth })
            foreach (PlateStartEndStyle startSty in Enum.GetValues(typeof(PlateStartEndStyle)))
            foreach (PlateTopEndStyle endSty in Enum.GetValues(typeof(PlateTopEndStyle)))
            {
                var p = BaseParams();
                p.LayoutType = StairLayoutType.Straight;
                p.StringerType = st;
                p.PlateWidth = 280.0;
                p.PlateTopMargin = 45.0;
                p.PlateWaistHeight = 100.0;
                p.PlateStartStyle = startSty;
                p.PlateStartExt = 160.0;
                p.PlateEndStyle = endSty;
                p.PlateEndExt = 180.0;
                p.PlateNotchDepth = 110.0;

                var res = StairGeometryEngine.Build(p);
                Assert.True(res.Success, $"Failed for {st}/{startSty}/{endSty}");
                var plates = res.Plates.Where(pl => pl.AssemblyGroup == "STRINGER").ToList();
                Assert.Equal(2, plates.Count);
                foreach (var pl in plates)
                {
                    Assert.True(pl.Points.Count >= 4);
                    if (startSty == PlateStartEndStyle.HorizontalFoot)
                        Assert.True(pl.Points.Min(pt => pt.X) <= -159.0);
                    if (startSty == PlateStartEndStyle.SlabDropApron)
                        Assert.True(pl.Points.Min(pt => pt.Z) <= -159.0);
                    if (endSty == PlateTopEndStyle.HorizontalStub || endSty == PlateTopEndStyle.SeatedNotch)
                        Assert.True(pl.Points.Max(pt => pt.X) >= res.TotalRun + 179.0);
                }
            }
        }

        [Theory]
        [InlineData(StringerType.Monocoque, 1)]
        [InlineData(StringerType.Dualcoque, 2)]
        [InlineData(StringerType.PlateStraight, 2)]
        public void BasePlates_AndTreadSideGap_GenerateExpectedGeometry(StringerType st, int expectedStringerBps)
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Straight;
            p.StringerType = st;
            p.BasePlateEnabled = true;
            p.BasePlateThickness = 15.0;
            p.BasePlateWidth = 220.0;
            p.BasePlateLength = 260.0;
            p.ColumnMode = ColumnPlacementMode.TopEnd;
            p.TreadSideGap = 2.5;

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);

            var strBps = res.Plates.Where(pl => pl.Name == "BASE_PLATE" && pl.AssemblyGroup == "STRINGER").ToList();
            Assert.Equal(expectedStringerBps, strBps.Count);
            Assert.All(strBps, bp =>
            {
                Assert.Equal(15.0, bp.Thickness, 6);
                Assert.Equal(15.0, bp.Points[0].Z, 6);
                Assert.Equal(BeamDepth.Behind, bp.DepthPosition);
            });

            var colBps = res.Plates.Where(pl => pl.Name == "BASE_PLATE" && pl.AssemblyGroup != null && pl.AssemblyGroup.StartsWith("COLUMN_")).ToList();
            Assert.Equal(2, colBps.Count);

            // TreadSideGap = 2.5 mm her iki yanda -> basamak genisligi W - 5.0 = 995 mm
            var t1Front = res.Beams.First(b => b.AssemblyGroup == "TREAD_1" && b.Role == BeamRole.TreadFront);
            Assert.Equal(995.0, Math.Abs(t1Front.End.Y - t1Front.Start.Y), 6);
        }

        [Theory]
        [InlineData(0.0)]
        [InlineData(25.0)]
        [InlineData(-60.0)]
        public void HorizontalStub_TopEdge_AlignsExactlyWithTopElevationPlusOffset(double zOff)
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Straight;
            p.StringerType = StringerType.PlateStraight;
            p.PlateWidth = 280.0;
            p.PlateTopMargin = 45.0;
            p.PlateEndStyle = PlateTopEndStyle.HorizontalStub;
            p.PlateEndExt = 180.0;
            p.PlateEndZOffset = zOff;

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            var pl = res.Plates.First(x => x.AssemblyGroup == "STRINGER");
            double expectedTopZ = res.TotalRise + zOff;
            // Yatay uzantinin en uzak ucundaki ust nokta tam Z2 + zOff olmali (yukarida kalmaz!)
            double maxX = pl.Points.Max(pt => pt.X);
            double topZAtEnd = pl.Points.Where(pt => Math.Abs(pt.X - maxX) < 1e-4).Max(pt => pt.Z);
            Assert.Equal(expectedTopZ, topZAtEnd, 4);
        }

        [Fact]
        public void BoltGridHelper_ParsesTeklaSpacings_AndDeletes1BasedIndices()
        {
            System.Collections.Generic.List<double> xs, ys;
            BoltGridHelper.BuildXY("140", "120", "", out xs, out ys);
            Assert.Equal(4, xs.Count);
            Assert.Equal(-70.0, xs[0], 6);
            Assert.Equal(70.0, xs[1], 6);
            Assert.Equal(-60.0, ys[0], 6);
            Assert.Equal(60.0, ys[2], 6);

            // 2. ve 4. delikleri iptal et -> 2 delik kalir (1. ve 3.)
            BoltGridHelper.BuildXY("140", "120", "2 4", out xs, out ys);
            Assert.Equal(2, xs.Count);
            Assert.All(xs, x => Assert.Equal(-70.0, x, 6));

            // "2*70" -> 3 kolon (-70, 0, +70) x 2 satir = 6 delik, "1,6" iptal -> 4 delik
            BoltGridHelper.BuildXY("2*70", "100", "1,6", out xs, out ys);
            Assert.Equal(4, xs.Count);
        }

        [Fact]
        public void SelectiveConnections_ClipAngles_ColumnBasePlates_AndBoltDeletion_WorkTogether()
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Straight;
            p.StringerType = StringerType.PlateStraight;
            p.StringerBottomConn = StringerBottomConnType.BasePlateAndAngle;
            p.StringerTopConn = StringerTopConnType.EndPlate;
            p.BasePlateClass = "33";
            p.BasePlateName = "STR_TP";
            p.BasePlatePartPrefix = "STP";
            p.BasePlatePartStart = 7;

            p.ColumnMode = ColumnPlacementMode.TopEnd;
            p.ColumnBasePlateEnabled = true;
            p.ColumnBasePlateThickness = 18.0;
            p.ColumnBasePlateWidth = 240.0;
            p.ColumnBasePlateLength = 260.0;
            p.ColumnBasePlateClass = "44";
            p.ColumnBasePlateName = "COL_TP";
            p.ColumnBasePlatePartPrefix = "CTP";
            p.ColumnBasePlatePartStart = 9;

            p.ClipAngleProfile = "L90*90*9";
            p.ClipAngleClass = "66";
            p.ClipAngleName = "ANG_CONN";
            p.ClipAnglePartPrefix = "KS";

            p.BoltMode = BoltCreationMode.BoltsAndHoles;
            p.BoltDistX = "140";
            p.BoltDistY = "120";
            p.BoltDeleteList = "2"; // 4 delikten 1 iptal -> 3 delik
            p.ColumnBoltDistX = "160";
            p.ColumnBoltDistY = "160";
            p.ColumnBoltDeleteList = "1 4"; // 4 delikten 2 iptal -> 2 delik

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);

            var strPlates = res.Plates.Where(pl => pl.Name == "STR_TP").ToList();
            Assert.Equal(4, strPlates.Count); // 2 taban + 2 ust alin plakasi
            Assert.All(strPlates, pl => { Assert.Equal("33", pl.Class); Assert.Equal("STP", pl.PartPrefix); Assert.Equal(7, pl.PartStartNumber); });

            var colPlates = res.Plates.Where(pl => pl.Name == "COL_TP").ToList();
            Assert.Equal(2, colPlates.Count);
            Assert.All(colPlates, pl => { Assert.Equal(18.0, pl.Thickness, 6); Assert.Equal("44", pl.Class); Assert.Equal("CTP", pl.PartPrefix); Assert.Equal(9, pl.PartStartNumber); });

            var angles = res.Beams.Where(b => b.Name == "ANG_CONN").ToList();
            Assert.Equal(2, angles.Count);
            Assert.All(angles, a => { Assert.Equal("L90*90*9", a.Profile); Assert.Equal("66", a.Class); });

            // Civata gruplari ve delik iptali kontrolu
            var colBolts = res.Bolts.Where(b => b.PrimaryPartTag != null && b.PrimaryPartTag.StartsWith("BP_COL_")).ToList();
            Assert.Equal(2, colBolts.Count);
            Assert.All(colBolts, b => { Assert.True(b.CreateBolts); Assert.Equal(2, b.DistX.Count); });

            var strBpBolts = res.Bolts.Where(b => b.PrimaryPartTag != null && (b.PrimaryPartTag.StartsWith("BP_STR_") || b.PrimaryPartTag.StartsWith("EP_STR_"))).ToList();
            Assert.Equal(4, strBpBolts.Count);
            Assert.All(strBpBolts, b => Assert.Equal(3, b.DistX.Count));
        }

        [Theory]
        [InlineData(StringerType.PlateStraight, 150.0, 120.0)]
        [InlineData(StringerType.PlateSawtooth, 150.0, 120.0)]
        [InlineData(StringerType.PlateStraight, 0.0, 120.0)]
        [InlineData(StringerType.PlateStraight, -100.0, 120.0)]
        public void VerticalDropTab_NeverPenetratesHeaderBeam_AndRespectsZeroAndNegativeExt(StringerType st, double ext, double dropH)
        {
            var p = BaseParams();
            p.LayoutType = StairLayoutType.Straight;
            p.StringerType = st;
            p.PlateWidth = 280.0;
            p.PlateTopMargin = 45.0;
            p.PlateWaistHeight = 80.0;
            p.PlateEndStyle = PlateTopEndStyle.VerticalDropTab;
            p.PlateEndExt = ext;
            p.PlateNotchDepth = dropH;

            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            var pl = res.Plates.First(x => x.AssemblyGroup == "STRINGER");
            double maxX = pl.Points.Max(pt => pt.X);

            // Kiris alnina ASLA girmez (maxX <= TotalRun)
            Assert.True(maxX <= res.TotalRun + 1e-4, $"VerticalDropTab penetrated beam! maxX={maxX}, TotalRun={res.TotalRun}");
            if (ext > 0.5)
            {
                Assert.Equal(res.TotalRun, maxX, 4);
                // Kulak asagi inmis olmali
                double minZAtFace = pl.Points.Where(pt => Math.Abs(pt.X - res.TotalRun) < 1e-3).Min(pt => pt.Z);
                Assert.True(minZAtFace < res.TotalRise - 250.0);
            }
            else if (ext < -0.5)
            {
                Assert.Equal(res.TotalRun + ext, maxX, 4);
            }
            else
            {
                Assert.Equal(res.TotalRun, maxX, 4);
            }
        }

        [Theory]
        [InlineData(5.0)]
        [InlineData(0.0)]
        [InlineData(-100.0)]
        public void PlateEndStyles_HaveNoInvisibleBarrier_ForSmallZeroAndNegativeExt(double ext)
        {
            // 1) HorizontalStub: maxX = TotalRun + ext (20mm veya xBotM+20 bariyeri YOK)
            var pStub = BaseParams();
            pStub.LayoutType = StairLayoutType.Straight;
            pStub.StringerType = StringerType.PlateStraight;
            pStub.PlateEndStyle = PlateTopEndStyle.HorizontalStub;
            pStub.PlateEndExt = ext;
            var rStub = StairGeometryEngine.Build(pStub);
            Assert.True(rStub.Success);
            double maxXStub = rStub.Plates.First(x => x.AssemblyGroup == "STRINGER").Points.Max(pt => pt.X);
            Assert.Equal(rStub.TotalRun + ext, maxXStub, 4);

            // 2) HorizontalFoot: minX = -nosing - ext (20mm bariyeri YOK)
            var pFoot = BaseParams();
            pFoot.LayoutType = StairLayoutType.Straight;
            pFoot.StringerType = StringerType.PlateStraight;
            pFoot.TreadNosing = 0.0;
            pFoot.PlateStartStyle = PlateStartEndStyle.HorizontalFoot;
            pFoot.PlateStartExt = ext;
            var rFoot = StairGeometryEngine.Build(pFoot);
            Assert.True(rFoot.Success);
            double minXFoot = rFoot.Plates.First(x => x.AssemblyGroup == "STRINGER").Points.Min(pt => pt.X);
            Assert.Equal(-ext, minXFoot, 4);

            // 3) SeatedNotch: pozitif, sifir ve negatif ext/notch degerlerinde bariyersiz gecerli kontur
            var pNotch = BaseParams();
            pNotch.LayoutType = StairLayoutType.Straight;
            pNotch.StringerType = StringerType.PlateStraight;
            pNotch.PlateEndStyle = PlateTopEndStyle.SeatedNotch;
            pNotch.PlateEndExt = ext;
            pNotch.PlateNotchDepth = ext;
            var rNotch = StairGeometryEngine.Build(pNotch);
            Assert.True(rNotch.Success);
            var plNotch = rNotch.Plates.First(x => x.AssemblyGroup == "STRINGER");
            Assert.True(plNotch.Points.Count >= 4);
            double maxXNotch = plNotch.Points.Max(pt => pt.X);
            if (ext > 0.5) Assert.Equal(rNotch.TotalRun + ext, maxXNotch, 4);
            else Assert.Equal(rNotch.TotalRun, maxXNotch, 4);
        }
    }
}
