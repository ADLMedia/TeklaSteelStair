using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace StairCore.Engines
{
    /// <summary>Tekla profil dizesinden (L50*50*5, RHS200*100*6 ...) yaklasik yukseklik/genislik cikarir.</summary>
    public static class ProfileDimensionParser
    {
        private static readonly Regex Rx = new Regex(@"^\s*([A-Za-z]+)\s*([0-9.,]+(?:\s*[*xX]\s*[0-9.,]+)*)", RegexOptions.Compiled);

        // Anma, h, b, govde, flans (mm)
        private static readonly Dictionary<string, double[]> Rolled = Load(new[]
        {
            "IPE:80 80 46 3.8 5.2;100 100 55 4.1 5.7;120 120 64 4.4 6.3;140 140 73 4.7 6.9;160 160 82 5 7.4;180 180 91 5.3 8;200 200 100 5.6 8.5;220 220 110 5.9 9.2;240 240 120 6.2 9.8;270 270 135 6.6 10.2;300 300 150 7.1 10.7;330 330 160 7.5 11.5;360 360 170 8 12.7;400 400 180 8.6 13.5",
            "HEA:100 96 100 5 8;120 114 120 5 8;140 133 140 5.5 8.5;160 152 160 6 9;180 171 180 6 9.5;200 190 200 6.5 10;220 210 220 7 11;240 230 240 7.5 12;260 250 260 7.5 12.5;280 270 280 8 13;300 290 300 8.5 14",
            "HEB:100 100 100 6 10;120 120 120 6.5 11;140 140 140 7 12;160 160 160 8 13;180 180 180 8.5 14;200 200 200 9 15;220 220 220 9.5 16;240 240 240 10 17;260 260 260 10 17.5;280 280 280 10.5 18;300 300 300 11 19",
            "UPN:80 80 45 6 8;100 100 50 6 8.5;120 120 55 7 9;140 140 60 7 10;160 160 65 7.5 10.5;180 180 70 8 11;200 200 75 8.5 11.5;220 220 80 9 12.5;240 240 85 9.5 13;260 260 90 10 14;280 280 95 10 15;300 300 100 10 16",
            "UPE:80 80 50 4 7;100 100 55 4.5 7.5;120 120 60 5 8;140 140 65 5 9;160 160 70 5.5 9.5;180 180 75 5.5 10.5;200 200 80 6 11;220 220 85 6.5 12;240 240 90 7 12.5;270 270 95 7.5 13.5;300 300 100 9.5 15"
        });

        private static Dictionary<string, double[]> Load(string[] series)
        {
            var d = new Dictionary<string, double[]>();
            foreach (string s in series)
            {
                string[] kv = s.Split(':');
                foreach (string row in kv[1].Split(';'))
                {
                    string[] c = row.Split(' ');
                    var v = new double[4];
                    for (int i = 0; i < 4; i++) v[i] = double.Parse(c[i + 1], CultureInfo.InvariantCulture);
                    d[kv[0] + c[0]] = v;
                }
            }
            return d;
        }

        /// <summary>Tablodaki hadde profilinin h, b, govde ve flans olculeri.</summary>
        public static bool TryRolled(string profile, out double h, out double b, out double web, out double flange)
        {
            h = b = web = flange = 0;
            double[] v;
            if (string.IsNullOrEmpty(profile) || !Rolled.TryGetValue(profile.Replace(" ", "").ToUpperInvariant(), out v)) return false;
            h = v[0]; b = v[1]; web = v[2]; flange = v[3];
            return true;
        }

        public static void Parse(string profile, out double height, out double width)
        {
            height = 50; width = 50;
            if (string.IsNullOrEmpty(profile)) return;
            double web, flange, rh, rb;
            if (TryRolled(profile, out rh, out rb, out web, out flange)) { height = rh; width = rb; return; }
            Match m = Rx.Match(profile);
            if (!m.Success) return;
            string kind = m.Groups[1].Value.ToUpperInvariant();
            var nums = new List<double>();
            foreach (string part in m.Groups[2].Value.Split('*', 'x', 'X'))
            {
                double d;
                if (double.TryParse(part.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) nums.Add(d);
            }
            if (nums.Count == 0) return;

            switch (kind)
            {
                case "L":
                case "RHS":
                case "SHS":
                case "RHS_":
                    height = nums[0];
                    width = nums.Count > 1 ? nums[1] : nums[0];
                    break;
                case "FL":
                    height = nums[0];
                    width = nums.Count > 1 ? nums[1] : nums[0];
                    break;
                case "PL":
                    // PLt*b : kalinlik*genislik
                    height = nums.Count > 1 ? Math.Max(nums[0], nums[1]) : nums[0];
                    width = nums.Count > 1 ? Math.Min(nums[0], nums[1]) : nums[0];
                    break;
                case "HEA":
                case "HEB":
                case "HEM":
                case "IPE":
                case "UPN":
                case "UPE":
                    height = nums[0];
                    width = kind.StartsWith("HE") ? nums[0] : nums[0] * 0.5;
                    break;
                case "D":
                case "CHS":
                case "RO":
                case "O":
                case "PD":
                case "PIPE":
                case "RD":
                    height = nums[0];
                    width = nums[0];
                    break;
                default:
                    height = nums[0];
                    width = nums.Count > 1 ? nums[1] : nums[0];
                    break;
            }
        }

        public static double Height(string profile) { double h, w; Parse(profile, out h, out w); return h; }
        public static double Width(string profile) { double h, w; Parse(profile, out h, out w); return w; }
    }
}
