using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using StairCore.Engines;
using StairCore.Math3D;
using StairCore.Models;

namespace StairProPlugin.Plugin
{
    /// <summary>SteelRailing penceresinin degerlerini hesap parametrelerine cevirir; model ve onizleme ayni yolu kullanir.</summary>
    internal static class RailingMapper
    {
        public static StairParameters Map(SteelRailingData raw, Func<object, bool> isUnset, out RailingRunInput input)
        {
            Dictionary<string, string> last = UserDefaultsStore.Load(UserDefaultsStore.RailingFile), builtIn = UserDefaultsStore.GetBuiltInDefaults(UserDefaultsStore.RailingFile);
            int filled;
            SteelRailingData d = BlankInputFiller.Fill(raw, last, builtIn, isUnset, out filled);

            // Ortak alanlar Pro eslemesinden gecer; merdiven alanlari yerlesik varsayilanda kalir, sonucu etkilemez
            StairProPluginData all = BlankInputFiller.Fill(new StairProPluginData(), builtIn, builtIn, delegate { return true; }, out filled);
            foreach (FieldInfo f in typeof(SteelRailingData).GetFields())
            {
                FieldInfo to = typeof(StairProPluginData).GetField(f.Name);
                if (to != null) to.SetValue(all, f.GetValue(d));
            }
            StairParameters p = new ParameterMapper(delegate { return false; }, UserDefaultsStore.RailingFile).Map(all, 0.0, 3000.0, 1000.0, new List<string>(), out filled);

            input = new RailingRunInput
            {
                FloorOnLeft = d.RsFloorSide != 1,
                WallHandrailOnly = d.RsType == 1,
                Closed = d.RsClosed == 1,
                EdgeDepth = d.RsEdgeDepth,
                FloorFinish = d.RsFloorFin
            };
            return p;
        }

        public static void SaveLine(List<Point3> pts)
        {
            var s = new List<string>();
            foreach (Point3 q in pts) s.Add(string.Format(CultureInfo.InvariantCulture, "{0:0.#};{1:0.#};{2:0.#}", q.X, q.Y, q.Z));
            UserDefaultsStore.SaveLine(string.Join("|", s.ToArray()));
        }

        /// <summary>Son secilen hat; bozuksa ya da yoksa false ve liste bos kalir.</summary>
        public static bool TryLoadLine(List<Point3> pts)
        {
            string line = UserDefaultsStore.GetString(UserDefaultsStore.Load(UserDefaultsStore.RailingFile), "LastLine", "");
            foreach (string s in line.Split('|'))
            {
                string[] c = s.Split(';');
                double x, y, z;
                if (c.Length != 3 || !Num(c[0], out x) || !Num(c[1], out y) || !Num(c[2], out z)) { pts.Clear(); return false; }
                pts.Add(new Point3(x, y, z));
            }
            return pts.Count >= 2;
        }

        /// <summary>Henuz hat secilmediyse gosterilen ornek; doseme hep kosenin icinde kalir.</summary>
        public static void SampleLine(RailingRunInput input)
        {
            double y = input.FloorOnLeft ? 2500 : -2500;
            input.Points.Add(new Point3(0, 0, 0));
            input.Points.Add(new Point3(4000, 0, 0));
            input.Points.Add(new Point3(4000, y, 0));
            if (input.Closed) input.Points.Add(new Point3(0, y, 0));
        }

        private static bool Num(string s, out double v) { return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v); }
    }
}
