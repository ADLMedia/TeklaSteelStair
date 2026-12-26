using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using StairCore.Engines;
using StairCore.Models;
using StairCore.Preview;
using Xunit;

namespace StairCore.Tests
{
    public class PreviewTests
    {
        [Fact]
        public void EveryStairType_IsDrawnInEveryView()
        {
            foreach (StairLayoutType layout in Enum.GetValues(typeof(StairLayoutType)))
                foreach (StringerType str in Enum.GetValues(typeof(StringerType)))
                    foreach (TreadType tread in Enum.GetValues(typeof(TreadType)))
                    {
                        var p = new StairParameters { LayoutType = layout, StringerType = str, TreadType = tread, PickedVerticalRise = 3000, FirstFlightRisers = 6, RailingLeftConfig = RailingSideConfig.FullGuardrail };
                        PreviewScene s = PreviewScene.Build(StairGeometryEngine.Build(p), p.StairWidth);
                        foreach (PreviewCamera c in new[] { PreviewCamera.Iso(), PreviewCamera.Side(), PreviewCamera.Plan() })
                        {
                            int[] px = PreviewRenderer.Render(s, c, 160, 120, false);
                            int drawn = px.Count(v => (v & 0xFFFFFF) != PreviewRenderer.Background);
                            Assert.True(drawn > 300, layout + "/" + str + "/" + tread + " drew " + drawn);
                            for (int x = 0; x < 160; x++) Assert.Equal(PreviewRenderer.Background, px[x] & 0xFFFFFF); // fits the frame
                        }
                    }
        }

        [Fact]
        public void EmptyResult_GivesPlainBackground()
        {
            PreviewScene s = PreviewScene.Build(StairGeometryEngine.Build(new StairParameters { PickedVerticalRise = -5 }), 1000);
            Assert.True(s.IsEmpty);
            Assert.All(PreviewRenderer.Render(s, PreviewCamera.Iso(), 20, 20, true), v => Assert.Equal(PreviewRenderer.Background, v & 0xFFFFFF));
        }

        [Fact]
        public void ConcaveOutline_IsFilledExactly()
        {
            var x = new double[] { 0, 10, 10, 4, 4, 0 }; var y = new double[] { 0, 0, 3, 3, 9, 9 };
            double a = PreviewRenderer.Triangles(x, y).Sum(t => Math.Abs((x[t[1]] - x[t[0]]) * (y[t[2]] - y[t[0]]) - (y[t[1]] - y[t[0]]) * (x[t[2]] - x[t[0]])) / 2);
            Assert.Equal(54.0, a, 6);
        }

        [Fact]
        public void EveryNotice_HasAnEnglishText()
        {
            string root = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(root, "src", "StairCore"))) root = Path.GetDirectoryName(root.TrimEnd(Path.DirectorySeparatorChar));
            int n = 0;
            foreach (string f in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories).Where(q => !q.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)))
                foreach (Match m in Regex.Matches(File.ReadAllText(f), "(?:Warnings\\.Add|res\\.Errors\\.Add|\\be\\.Add|Warn|notes\\.Add|list\\.Add)\\((?:res, )?(.*)\\);"))
                {
                    var parts = Regex.Matches(m.Groups[1].Value, "\"([^\"]*)\"").Cast<Match>().Select(q => q.Groups[1].Value).Where(q => q != "0.#" && q != "0").ToArray();
                    if (parts.Length == 0) continue;
                    string text = (m.Groups[1].Value.StartsWith("\"") ? "" : "7") + string.Join("7", parts);
                    n++;
                    Assert.True(NoticeText.Localize(text, false) != text, Path.GetFileName(f) + ": " + text);
                }
            Assert.True(n > 20, "found " + n);
        }
    }
}
