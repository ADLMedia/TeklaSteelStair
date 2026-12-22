using System;
using System.Collections.Generic;
using System.Linq;
using StairCore.Engines;
using StairCore.Models;
using StairCore.Output;
using Xunit;

namespace StairCore.Tests
{
    public class AssemblyModeTests
    {
        private class MainInfo
        {
            public int MainCount;
            public string Parent;
            public bool Sub;
            public bool Site;
            public int Total;
        }

        private static StairParameters Make(StairLayoutType layout, TreadType tread, ComponentAssemblyMode mode)
        {
            return new StairParameters
            {
                UseCustomElevations = true, StartElevation = 0, EndElevation = 3000, AutoRiserCount = false,
                RiserCount = 16, FirstFlightRisers = 8, StairWidth = 1000, Going = 260,
                LandingLength = 1100, FlightGap = 150, TreadStiffenerCount = 2,
                LayoutType = layout, TreadType = tread, TreadAssemblyMode = mode
            };
        }

        private static bool IsIndependentGroup(string g)
        {
            if (string.IsNullOrEmpty(g)) return false;
            return g.StartsWith("TREAD_") || g.StartsWith("COLUMN_") || g == "LANDING" || g == "TOP_LANDING";
        }

        private static Dictionary<string, MainInfo> Collect(StairGeometryResult res)
        {
            var map = new Dictionary<string, MainInfo>();
            Action<string, bool, string, bool, bool> add = (g, isMain, parent, sub, site) =>
            {
                if (!IsIndependentGroup(g)) return;
                MainInfo mi;
                if (!map.TryGetValue(g, out mi)) { mi = new MainInfo(); map[g] = mi; }
                mi.Total++;
                if (isMain) { mi.MainCount++; mi.Parent = parent; mi.Sub = sub; mi.Site = site; }
            };
            foreach (var b in res.Beams) add(b.AssemblyGroup, b.IsGroupMainPart, b.ParentAssemblyGroup, b.ConnectAsSubAssembly, b.ConnectAsSiteWeld);
            foreach (var b in res.PolyBeams) add(b.AssemblyGroup, b.IsGroupMainPart, b.ParentAssemblyGroup, b.ConnectAsSubAssembly, b.ConnectAsSiteWeld);
            foreach (var b in res.Plates) add(b.AssemblyGroup, b.IsGroupMainPart, b.ParentAssemblyGroup, b.ConnectAsSubAssembly, b.ConnectAsSiteWeld);
            return map;
        }

        [Fact]
        public void DefaultMode_IsIndependent()
        {
            Assert.Equal(ComponentAssemblyMode.Independent, new StairParameters().TreadAssemblyMode);
        }

        [Theory]
        [InlineData(StairLayoutType.Straight, TreadType.FramedWithStiffeners)]
        [InlineData(StairLayoutType.Turn90LandingRight, TreadType.FramedWithStiffeners)]
        [InlineData(StairLayoutType.Turn90Winder3Right, TreadType.FramedWithStiffeners)]
        [InlineData(StairLayoutType.Turn180LandingLeft, TreadType.FramedWithStiffeners)]
        [InlineData(StairLayoutType.Straight, TreadType.UBentPlate)]
        [InlineData(StairLayoutType.Turn90LandingRight, TreadType.UBentPlate)]
        [InlineData(StairLayoutType.Turn90Winder3Right, TreadType.UBentPlate)]
        public void EveryGroup_HasExactlyOneMain_AndModeLinksAreCorrect(StairLayoutType layout, TreadType tread)
        {
            foreach (ComponentAssemblyMode mode in Enum.GetValues(typeof(ComponentAssemblyMode)))
            {
                var res = StairGeometryEngine.Build(Make(layout, tread, mode));
                Assert.True(res.Success);
                var map = Collect(res);
                Assert.True(map.Count > 0);
                Assert.True(map.Keys.Count(k => k.StartsWith("TREAD_")) >= res.TreadCount - 1);

                foreach (var kv in map)
                {
                    Assert.Equal(1, kv.Value.MainCount);
                    switch (mode)
                    {
                        case ComponentAssemblyMode.Independent:
                            Assert.Null(kv.Value.Parent);
                            Assert.False(kv.Value.Sub);
                            Assert.False(kv.Value.Site);
                            break;
                        case ComponentAssemblyMode.SiteWelded:
                            Assert.Equal("STRINGER", kv.Value.Parent);
                            Assert.False(kv.Value.Sub);
                            Assert.True(kv.Value.Site);
                            break;
                        default:
                            Assert.Equal("STRINGER", kv.Value.Parent);
                            Assert.True(kv.Value.Sub);
                            Assert.False(kv.Value.Site);
                            break;
                    }
                }
            }
        }

        [Theory]
        [InlineData(ComponentAssemblyMode.Independent)]
        [InlineData(ComponentAssemblyMode.SiteWelded)]
        [InlineData(ComponentAssemblyMode.SubAssemblyToStringer)]
        public void LandingsAndColumns_FollowMode(ComponentAssemblyMode mode)
        {
            var p = Make(StairLayoutType.Turn90LandingRight, TreadType.FramedWithStiffeners, mode);
            p.TopLandingEnabled = true;
            p.TopLandingLength = 800.0;
            p.ColumnMode = ColumnPlacementMode.Both;
            p.ColumnProfile = "P100*100*4";
            var res = StairGeometryEngine.Build(p);
            Assert.True(res.Success);
            var map = Collect(res);
            Assert.True(map.ContainsKey("LANDING"));
            Assert.True(map.ContainsKey("TOP_LANDING"));
            Assert.Equal(4, map.Keys.Count(k => k.StartsWith("COLUMN_")));
            foreach (var kv in map)
            {
                Assert.Equal(1, kv.Value.MainCount);
                Assert.Equal(mode == ComponentAssemblyMode.Independent ? null : "STRINGER", kv.Value.Parent);
                Assert.Equal(mode == ComponentAssemblyMode.SubAssemblyToStringer, kv.Value.Sub);
                Assert.Equal(mode == ComponentAssemblyMode.SiteWelded, kv.Value.Site);
            }
        }

        [Fact]
        public void Independent_Treads_NeverShareAssemblyWithStringer()
        {
            var res = StairGeometryEngine.Build(Make(StairLayoutType.Turn90LandingRight, TreadType.FramedWithStiffeners, ComponentAssemblyMode.Independent));
            Assert.True(res.Success);
            var strGroupMains = res.Beams.Count(b => b.AssemblyGroup == "STRINGER" && b.IsGroupMainPart)
                              + res.Plates.Count(b => b.AssemblyGroup == "STRINGER" && b.IsGroupMainPart);
            Assert.Equal(1, strGroupMains);
            Assert.DoesNotContain(res.Beams, b => IsIndependentGroup(b.AssemblyGroup) && b.ParentAssemblyGroup != null);
        }
    }
}
