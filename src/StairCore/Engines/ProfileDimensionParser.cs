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

        public static void Parse(string profile, out double height, out double width)
        {
            height = 50; width = 50;
            if (string.IsNullOrEmpty(profile)) return;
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
